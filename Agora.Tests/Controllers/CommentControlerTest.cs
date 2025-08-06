using Agora.Controllers;
using Agora.Models.Domain;
using Agora.Repositories;
using Agora.Data;
using Agora.Models.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace Agora.Tests.Controllers
{
    public class CommentControllerTests
    {
        private readonly Mock<ICommentRepository> _commentRepositoryMock;
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<ILogger<CommentController>> _loggerMock;
        private readonly CommentController _controller;

        public CommentControllerTests()
        {
            _commentRepositoryMock = new Mock<ICommentRepository>();
            _loggerMock = new Mock<ILogger<CommentController>>();

            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(userStoreMock.Object, null, null, null, null, null, null, null, null);

            _controller = new CommentController(_commentRepositoryMock.Object, _userManagerMock.Object, _loggerMock.Object);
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
        public async Task CreateAsync_ReturnsOk_WhenCommentIsCreated()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addCommentDto = new AddCommentDto
            {
                Body = "This is a test comment",
                PostId = Guid.NewGuid()
            };

            var createdComment = new Comment
            {
                Body = addCommentDto.Body,
                CreatedDate = DateTime.UtcNow,
                UserEmail = userEmail,
                PostId = addCommentDto.PostId,
                HandsEmails = [],
                HandsValue = [],
                Votes = 0
            };

            _commentRepositoryMock.Setup(repo => repo.CreateCommentAsync(It.IsAny<Comment>())).ReturnsAsync(createdComment);

            // Act
            var result = await _controller.CreateAsync(addCommentDto);

            //Assert
            void SetupHttpContext(string? email)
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
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<Comment>(okResult.Value);
            Assert.Equal(addCommentDto.Body, returnValue.Body);
        }

        [Fact]
        public async Task CreateAsync_ReturnsBadRequest_WhenModelStateIsInvalid()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var invalidDto = new AddCommentDto
            {
                Body = "", // Invalid, empty comment
                PostId = Guid.NewGuid()
            };

            _controller.ModelState.AddModelError("Body", "Body is required");

            // Act
            var result = await _controller.CreateAsync(invalidDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Bad Model", badRequestResult.Value);
        }

        [Fact]
        public async Task CreateAsync_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); // No user context

            var addCommentDto = new AddCommentDto
            {
                Body = "Test comment",
                PostId = Guid.NewGuid()
            };

            // Act
            var result = await _controller.CreateAsync(addCommentDto);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task CreateAsync_ReturnsNotFound_WhenCommentCreationFails()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addCommentDto = new AddCommentDto
            {
                Body = "Test comment",
                PostId = Guid.NewGuid()
            };

            _commentRepositoryMock.Setup(repo => repo.CreateCommentAsync(It.IsAny<Comment>())).ReturnsAsync((Comment?)null);

            // Act
            var result = await _controller.CreateAsync(addCommentDto);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Something went wrong", notFoundResult.Value);
        }

        [Fact]
        public async Task CreateAsync_LogsError_WhenCommentCreationFails()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addCommentDto = new AddCommentDto
            {
                Body = "Test comment",
                PostId = Guid.NewGuid()
            };

            _commentRepositoryMock.Setup(repo => repo.CreateCommentAsync(It.IsAny<Comment>())).ReturnsAsync((Comment?)null);

            // Act
            await _controller.CreateAsync(addCommentDto);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("CreateCommentAsync error")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

        [Fact]
        public async Task GetPaginatedCommentsBy_ReturnsOk_WhenCommentsExist()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var page = 1;
            var pageSize = 10;
            var filter = "recent";
            string userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var mockComments = new GetCommentsDto
            {
                Comments = new List<ReturnCommentDto>
        {
            new ReturnCommentDto { Body = "Test comment 1" },
            new ReturnCommentDto { Body = "Test comment 2" }
        },
                Images = new List<Agora.Models.Domain.Image?>(),
                PageNumber = page,
                PageSize = pageSize,
                Filter = filter
            };

            _commentRepositoryMock.Setup(repo => repo.GetAllCommentsFromPostAsync(postId, page, pageSize, filter, userEmail))
                .ReturnsAsync(mockComments);

            // Act
            var result = await _controller.GetPaginatedCommentsBy(postId, page, pageSize, filter);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<GetCommentsDto>(okResult.Value);
            Assert.Equal(2, returnValue.Comments.Count);
            Assert.Empty(returnValue.Images);
            Assert.Equal(page, returnValue.PageNumber);
            Assert.Equal(pageSize, returnValue.PageSize);
            Assert.Equal(filter, returnValue.Filter);
        }

        [Fact]
        public async Task GetPaginatedCommentsBy_ReturnsNoContent_WhenNoCommentsFound()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var page = 1;
            var pageSize = 10;
            string userEmail = "test@example.com";
            var filter = "recent";
            SetupHttpContext(userEmail);


            var emptyComments = new GetCommentsDto
            {
                Comments = new List<ReturnCommentDto>(),
                Images = new List<Agora.Models.Domain.Image?>(),
                PageNumber = page,
                PageSize = pageSize,
                Filter = filter
            };

            _commentRepositoryMock.Setup(repo => repo.GetAllCommentsFromPostAsync(postId, page, pageSize, filter, userEmail))
                .ReturnsAsync(emptyComments);

            // Act
            var result = await _controller.GetPaginatedCommentsBy(postId, page, pageSize, filter);

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetPaginatedCommentsBy_ReturnsBadRequest_WhenInvalidPageOrPageSize()
        {
            // Arrange
            var postId = Guid.NewGuid();
            string userEmail = "test@example.com";
            SetupHttpContext(userEmail);



            // Act
            var result1 = await _controller.GetPaginatedCommentsBy(postId, 0, 10, "recent");
            var result2 = await _controller.GetPaginatedCommentsBy(postId, 1, 0, "recent");

            // Assert
            Assert.IsType<BadRequestObjectResult>(result1);
            Assert.IsType<BadRequestObjectResult>(result2);
        }

        [Fact]
        public async Task GetPaginatedCommentsBy_ReturnsNotFound_WhenPostDoesNotExist()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var page = 1;
            var pageSize = 10;
            var filter = "recent";
            string userEmail = "test@example.com";
            SetupHttpContext(userEmail);



            _commentRepositoryMock.Setup(repo => repo.GetAllCommentsFromPostAsync(postId, page, pageSize, filter, userEmail))
                .ThrowsAsync(new KeyNotFoundException());

            // Act
            var result = await _controller.GetPaginatedCommentsBy(postId, page, pageSize, filter);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Post not found.", notFoundResult.Value);
        }

        [Fact]
        public async Task GetPaginatedCommentsBy_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var page = 1;
            var pageSize = 10;
            var filter = "recent";
            string userEmail = "test@example.com";
            SetupHttpContext(userEmail);



            _commentRepositoryMock.Setup(repo => repo.GetAllCommentsFromPostAsync(postId, page, pageSize, filter, userEmail))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.GetPaginatedCommentsBy(postId, page, pageSize, filter);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while retrieving comments.", serverErrorResult.Value);
        }

        [Fact]
        public async Task GetPaginatedCommentsBy_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var postId = Guid.NewGuid();
            var page = 1;
            var pageSize = 10;
            var filter = "recent";
            string userEmail = "test@example.com";
            SetupHttpContext(userEmail);



            _commentRepositoryMock.Setup(repo => repo.GetAllCommentsFromPostAsync(postId, page, pageSize, filter, userEmail))
                .ThrowsAsync(new Exception("Error"));

            // Act
            await _controller.GetPaginatedCommentsBy(postId, page, pageSize, filter);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error GetPaginatedCommentsBy")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }
        // DeleteComment
        [Fact]
        public async Task DeleteComment_ReturnsOk_WhenCommentIsDeleted()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var comment = new Comment { Id = commentId, UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(comment);

            _commentRepositoryMock.Setup(repo => repo.DeleteCommentAsync(commentId))
                .ReturnsAsync(comment);

            // Act
            var result = await _controller.DeleteComment(commentId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Deleted", okResult.Value);
        }

        [Fact]
        public async Task DeleteComment_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange – brak emaila w `HttpContext`
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var commentId = Guid.NewGuid();

            // Act
            var result = await _controller.DeleteComment(commentId);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task DeleteComment_ReturnsNotFound_WhenCommentDoesNotExist()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync((Comment?)null);

            // Act
            var result = await _controller.DeleteComment(commentId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Comment not found", notFoundResult.Value);
        }

        [Fact]
        public async Task DeleteComment_ReturnsBadRequest_WhenUserNotAuthorized()
        {
            // Arrange
            var userEmail = "test@example.com";
            var anotherUserEmail = "other@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var comment = new Comment { Id = commentId, UserEmail = anotherUserEmail }; // Nale¿y do innego u¿ytkownika

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(comment);

            // Act
            var result = await _controller.DeleteComment(commentId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("User Not Authorized", badRequestResult.Value);
        }

        [Fact]
        public async Task DeleteComment_ReturnsNotFound_WhenCommentIsAlreadyDeleted()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var comment = new Comment { Id = commentId, UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(comment);

            _commentRepositoryMock.Setup(repo => repo.DeleteCommentAsync(commentId))
                .ReturnsAsync((Comment?)null); // Komentarz ju¿ nie istnieje

            // Act
            var result = await _controller.DeleteComment(commentId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Comment not found", notFoundResult.Value);
        }

        [Fact]
        public async Task DeleteComment_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var comment = new Comment { Id = commentId, UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(comment);

            _commentRepositoryMock.Setup(repo => repo.DeleteCommentAsync(commentId))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.DeleteComment(commentId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task DeleteComment_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var comment = new Comment { Id = commentId, UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(comment);

            _commentRepositoryMock.Setup(repo => repo.DeleteCommentAsync(commentId))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.DeleteComment(commentId);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error DeleteComment")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

        //Update
        [Fact]
        public async Task UpdateCommentBody_ReturnsOk_WhenUpdateIsSuccessful()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var newBody = "Updated comment text";

            var existingComment = new Comment { Id = commentId, Body = "Old Body", UserEmail = userEmail };
            var updatedComment = new Comment { Id = commentId, Body = newBody, UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(existingComment);

            _commentRepositoryMock.Setup(repo => repo.EditCommentBodyAsync(commentId, newBody))
                .ReturnsAsync(updatedComment);

            // Act
            var result = await _controller.UpdateCommentBody(commentId, newBody);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<Comment>(okResult.Value);
            Assert.Equal(newBody, returnValue.Body);
        }

        [Fact]
        public async Task UpdateCommentBody_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange – brak emaila w `HttpContext`
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var commentId = Guid.NewGuid();
            var newBody = "Updated comment text";

            // Act
            var result = await _controller.UpdateCommentBody(commentId, newBody);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task UpdateCommentBody_ReturnsNotFound_WhenCommentDoesNotExist()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var newBody = "Updated comment text";

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync((Comment?)null); // Komentarz nie istnieje

            // Act
            var result = await _controller.UpdateCommentBody(commentId, newBody);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Comment not found", notFoundResult.Value);
        }

        [Fact]
        public async Task UpdateCommentBody_ReturnsBadRequest_WhenUserNotAuthorized()
        {
            // Arrange
            var userEmail = "test@example.com";
            var anotherUserEmail = "other@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var newBody = "Updated comment text";

            var existingComment = new Comment { Id = commentId, Body = "Old Body", UserEmail = anotherUserEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(existingComment);

            // Act
            var result = await _controller.UpdateCommentBody(commentId, newBody);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("User Not Authorized", badRequestResult.Value);
        }

        [Fact]
        public async Task UpdateCommentBody_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var newBody = "Updated comment text";

            var existingComment = new Comment { Id = commentId, Body = "Old Body", UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(existingComment);

            _commentRepositoryMock.Setup(repo => repo.EditCommentBodyAsync(commentId, newBody))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.UpdateCommentBody(commentId, newBody);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task UpdateCommentBody_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var commentId = Guid.NewGuid();
            var newBody = "Updated comment text";

            var existingComment = new Comment { Id = commentId, Body = "Old Body", UserEmail = userEmail };

            _commentRepositoryMock.Setup(repo => repo.GetCommentByIdAsync(commentId))
                .ReturnsAsync(existingComment);

            _commentRepositoryMock.Setup(repo => repo.EditCommentBodyAsync(commentId, newBody))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.UpdateCommentBody(commentId, newBody);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error UpdatePostBody")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

        //VoteOnComment

        [Fact]
        public async Task VoteOnComment_ReturnsOk_WhenVoteIsSuccessful()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var handRequestDto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = true
            };

            _commentRepositoryMock
                .Setup(repo => repo.PutHandDownOrUp(It.IsAny<HandRequestDto>(), userEmail))
                .ReturnsAsync(10); // Przyk³adowa liczba g³osów

            // Act
            var result = await _controller.VoteOnComment(handRequestDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(10L, okResult.Value);
        }

        [Fact]
        public async Task VoteOnComment_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            var handRequestDto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = true
            };

            // Act
            var result = await _controller.VoteOnComment(handRequestDto);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }

        [Fact]
        public async Task VoteOnComment_ReturnsUnauthorized_WhenEmailClaimIsMissing()
        {
            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, "TestUser") 
    };

            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var principal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };

            var handRequestDto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = true
            };

            // Act
            var result = await _controller.VoteOnComment(handRequestDto);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }


        [Fact]
        public async Task VoteOnComment_ReturnsBadRequest_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var handRequestDto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = false
            };

            _commentRepositoryMock
                .Setup(repo => repo.PutHandDownOrUp(It.IsAny<HandRequestDto>(), userEmail))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.VoteOnComment(handRequestDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Database error", badRequestResult.Value);
        }

        [Fact]
        public async Task VoteOnComment_LogsError_WhenExceptionThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var handRequestDto = new HandRequestDto
            {
                PostId = Guid.NewGuid(),
                UpOrDown = true
            };

            _commentRepositoryMock
                .Setup(repo => repo.PutHandDownOrUp(It.IsAny<HandRequestDto>(), userEmail))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.VoteOnComment(handRequestDto);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error VoteOnComment")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

    }
}
