using Agora.Controllers;
using Agora.Data;
using Agora.Models.Domain;
using Agora.Models.Dto;
using Agora.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;
using static System.Net.Mime.MediaTypeNames;

namespace Agora.Tests.Controllers
{
    public class PostControllerTests
    {
        private readonly Mock<IPostRepository> _postRepositoryMock;
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<IImageRepository> _imageRepositoryMock;
        private readonly Mock<ILogger<PostController>> _loggerMock;
        private readonly PostController _controller;

        public PostControllerTests()
        {
            _postRepositoryMock = new Mock<IPostRepository>();
            _imageRepositoryMock = new Mock<IImageRepository>();
            _loggerMock = new Mock<ILogger<PostController>>();

            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(userStoreMock.Object, null, null, null, null, null, null, null, null);

            _controller = new PostController(_postRepositoryMock.Object, _userManagerMock.Object, _imageRepositoryMock.Object, _loggerMock.Object);
        }

        private void SetupHttpContext(string? email)
        {
            var claims = new List<Claim>();

            if (!string.IsNullOrEmpty(email))
            {
                claims.Add(new Claim(ClaimTypes.Email, email));
            }

            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var principal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };
        }

        [Fact]
        public async Task CreateAsync_ReturnsOk_WhenPostIsCreated()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addPostDto = new AddPostDto
            {
                Title = "Test Title",
                Body = "Test Body",
                ForumId = Guid.NewGuid()
            };

            var createdPost = new Post
            {
                Title = addPostDto.Title,
                Body = addPostDto.Body,
                CreatedDate = DateTime.UtcNow,
                UserName = userEmail,
                ForumId = addPostDto.ForumId
            };

            _postRepositoryMock.Setup(repo => repo.CreatePostAsync(It.IsAny<Post>())).ReturnsAsync(createdPost);

            // Act
            var result = await _controller.CreateAsync(addPostDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnedPost = Assert.IsType<Post>(okResult.Value);
            Assert.Equal(addPostDto.Title, returnedPost.Title);
            Assert.Equal(userEmail, returnedPost.UserName);
        }

        [Fact]
        public async Task CreateAsync_ReturnsBadRequest_WhenModelStateIsInvalid()
        {
            // Arrange
            SetupHttpContext("test@example.com");
            _controller.ModelState.AddModelError("Title", "Required");

            var addPostDto = new AddPostDto();

            // Act
            var result = await _controller.CreateAsync(addPostDto);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsUnauthorized_WhenUserEmailMissing()
        {
            // Arrange
            SetupHttpContext(null);

            var addPostDto = new AddPostDto
            {
                Title = "Test",
                Body = "Test",
                ForumId = Guid.NewGuid()
            };

            // Act
            var result = await _controller.CreateAsync(addPostDto);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsNotFound_WhenRepositoryThrowsException()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addPostDto = new AddPostDto
            {
                Title = "Test",
                Body = "Test",
                ForumId = Guid.NewGuid()
            };

            _postRepositoryMock.Setup(repo => repo.CreatePostAsync(It.IsAny<Post>()))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.CreateAsync(addPostDto);

            // Assert
            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("DB Error", notFound.Value);
        }
        [Fact]
        public async Task GetPaginatedPostsBy_ReturnsOkResult_WithData()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            var userEmail = "user@example.com";
            var filter = "recent";
            var posts = new List<PostReturn>
            {
                new PostReturn { Title = "Post 1", UserName = "user1@example.com" },
                new PostReturn { Title = "Post 2", UserName = "user2@example.com" }
            };
            var postDto = new GetPostsDto { Posts = posts };

            var images = new List<Agora.Models.Domain.Image?> { new Agora.Models.Domain.Image(), new Agora.Models.Domain.Image() };

            SetupHttpContext(userEmail);

            _postRepositoryMock
                .Setup(repo => repo.GetAllPostsByVotes(forumId, 1, 10, filter, userEmail))
                .ReturnsAsync(postDto);

            _imageRepositoryMock
                .Setup(repo => repo.ReturnImageByEmailAsync(It.IsAny<string[]>()))
                .ReturnsAsync(new string[] { "img1.png", "img2.png" });

            // Act
            var result = await _controller.GetPaginatedPostsBy(forumId, 1, 10, filter);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<GetPostsDto>(okResult.Value);
            Assert.Equal(2, returnValue.Posts.Count);
        }

        [Fact]
        public async Task GetPaginatedPostsBy_ReturnsNoContent_WhenNoPosts()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            SetupHttpContext("test@example.com");

            var emptyDto = new GetPostsDto { Posts = new List<PostReturn>() };

            _postRepositoryMock
                .Setup(repo => repo.GetAllPostsByVotes(forumId, 1, 10, "popular", It.IsAny<string>()))
                .ReturnsAsync(emptyDto);

            // Act
            var result = await _controller.GetPaginatedPostsBy(forumId, 1, 10, "popular");

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task GetPaginatedPostsBy_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            SetupHttpContext("user@example.com");

            _postRepositoryMock
                .Setup(repo => repo.GetAllPostsByVotes(forumId, 1, 10, "latest", "user@example.com"))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.GetPaginatedPostsBy(forumId, 1, 10, "latest");

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("DB Error", badRequestResult.Value.ToString());
        }

        [Fact]
        public async Task GetPaginatedPostsBy_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            SetupHttpContext("user@example.com");

            _postRepositoryMock
                .Setup(repo => repo.GetAllPostsByVotes(forumId, 1, 10, "latest", It.IsAny<string>()))
                .ThrowsAsync(new Exception("Test error"));

            // Act
            await _controller.GetPaginatedPostsBy(forumId, 1, 10, "latest");

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((obj, type) => obj.ToString().Contains("Error GetPaginatedPostsBy")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()
                ),
                Times.Once
            );
        }
        [Fact]
        public async Task GetPostById_ReturnsOk_WhenPostFound()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var email = "test@example.com";
            SetupHttpContext(email);

            var post = new PostReturn { Id = postId, Title = "Test post" };
            _postRepositoryMock
                .Setup(repo => repo.GetPostByIdAsync(postId, email))
                .ReturnsAsync(post);

            // Act
            var result = await _controller.GetPostById(postId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<PostReturn>(okResult.Value);
            Assert.Equal(postId, returnValue.Id);
        }

        [Fact]
        public async Task GetPostById_ReturnsOk_WhenUserIsNotAuthenticated()
        {
            // Arrange
            var postId = Guid.NewGuid();
            SetupHttpContext(null); // brak e-maila

            var post = new PostReturn { Id = postId, Title = "Anonymous view" };
            _postRepositoryMock
                .Setup(repo => repo.GetPostByIdAsync(postId, ""))
                .ReturnsAsync(post);

            // Act
            var result = await _controller.GetPostById(postId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<PostReturn>(okResult.Value);
            Assert.Equal(postId, returnValue.Id);
        }

        [Fact]
        public async Task GetPostById_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var email = "user@example.com";
            SetupHttpContext(email);

            _postRepositoryMock
                .Setup(repo => repo.GetPostByIdAsync(postId, email))
                .ThrowsAsync(new Exception("DB error"));

            // Act
            var result = await _controller.GetPostById(postId);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB error", badRequest.Value);
        }

        [Fact]
        public async Task GetPostById_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var email = "user@example.com";
            SetupHttpContext(email);

            _postRepositoryMock
                .Setup(repo => repo.GetPostByIdAsync(postId, email))
                .ThrowsAsync(new Exception("Some error"));

            // Act
            await _controller.GetPostById(postId);

            // Assert
            _loggerMock.Verify(
                log => log.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error GetPostById")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
                Times.Once
            );
        }
        [Fact]
        public async Task UpdatePostBody_ReturnsOk_WhenPostUpdated()
        {
            // Arrange
            var userEmail = "test@example.com";
            var postId = Guid.NewGuid();
            var newBody = "Updated content";
            var updatedPost = new Post { Id = postId, Body = newBody };

            SetupHttpContext(userEmail);
            _postRepositoryMock.Setup(repo => repo.EditPostBody(postId, newBody)).ReturnsAsync(updatedPost);

            // Act
            var result = await _controller.UpdatePostBody(postId, newBody);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<Post>(okResult.Value);
            Assert.Equal(newBody, returnValue.Body);
        }

        [Fact]
        public async Task UpdatePostBody_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); // brak u¿ytkownika
            var postId = Guid.NewGuid();

            // Act
            var result = await _controller.UpdatePostBody(postId, "test");

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task UpdatePostBody_ReturnsNotFound_WhenPostIsNull()
        {
            // Arrange
            var userEmail = "test@example.com";
            var postId = Guid.NewGuid();

            SetupHttpContext(userEmail);
            _postRepositoryMock.Setup(repo => repo.EditPostBody(postId, It.IsAny<string>())).ReturnsAsync((Post?)null);

            // Act
            var result = await _controller.UpdatePostBody(postId, "New text");

            // Assert
            var notFound = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Post not found.", notFound.Value);
        }

        [Fact]
        public async Task UpdatePostBody_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            var postId = Guid.NewGuid();

            SetupHttpContext(userEmail);
            _postRepositoryMock.Setup(repo => repo.EditPostBody(postId, It.IsAny<string>()))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.UpdatePostBody(postId, "text");

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("DB Error", badRequest.Value!.ToString());
        }

        [Fact]
        public async Task UpdatePostBody_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            var postId = Guid.NewGuid();

            SetupHttpContext(userEmail);
            _postRepositoryMock.Setup(repo => repo.EditPostBody(postId, It.IsAny<string>()))
                .ThrowsAsync(new Exception("Some error"));

            // Act
            await _controller.UpdatePostBody(postId, "anything");

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("Error UpdatePostBody")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task DeletePost_ReturnsOk_WhenPostDeletedSuccessfully()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            var mockPost = new Post { Id = postId, Title = "Test", UserName = userEmail };

            _postRepositoryMock.Setup(repo => repo.DeletePost(postId))
                .ReturnsAsync(mockPost);

            // Act
            var result = await _controller.DeletePost(postId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Post Deleted", okResult.Value);
        }

        [Fact]
        public async Task DeletePost_ReturnsUnauthorized_WhenUserEmailMissing()
        {
            // Arrange
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext() 
            };

            var postId = Guid.NewGuid();

            // Act
            var result = await _controller.DeletePost(postId);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task DeletePost_ReturnsNotFound_WhenRepositoryThrowsException()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            _postRepositoryMock.Setup(repo => repo.DeletePost(postId))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.DeletePost(postId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("DB Error", notFoundResult.Value);
        }

        [Fact]
        public async Task DeletePost_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            _postRepositoryMock.Setup(repo => repo.DeletePost(postId))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.DeletePost(postId);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error DeletePost")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once
            );
        }
        [Fact]
        public async Task VoteOnPost_ReturnsOk_WithVoteCount()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var dto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = true
            };

            _postRepositoryMock.Setup(repo => repo.PutHandDownOrUp(dto, userEmail)).ReturnsAsync(42L);

            // Act
            var result = await _controller.VoteOnPost(dto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(42L, okResult.Value);
        }

        [Fact]
        public async Task VoteOnPost_ReturnsUnauthorized_WhenEmailClaimIsMissing()
        {
            // Arrange — brak emaila
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var dto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = true
            };

            // Act
            var result = await _controller.VoteOnPost(dto);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task VoteOnPost_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var dto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = false
            };

            _postRepositoryMock.Setup(repo => repo.PutHandDownOrUp(dto, userEmail))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.VoteOnPost(dto);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Database error", badRequest.Value);
        }

        [Fact]
        public async Task VoteOnPost_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var dto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = false
            };

            _postRepositoryMock.Setup(repo => repo.PutHandDownOrUp(dto, userEmail))
                .ThrowsAsync(new Exception("Something broke"));

            // Act
            await _controller.VoteOnPost(dto);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error VoteOnPost")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
                Times.Once
            );
        }

    }
}
