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
    public class ForumControllerTests
    {
        private readonly Mock<IForumRepository> _forumRepositoryMock;
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly Mock<ILogger<ForumController>> _loggerMock;
        private readonly ForumController _controller;

        public ForumControllerTests()
        {
            _forumRepositoryMock = new Mock<IForumRepository>();
            _loggerMock = new Mock<ILogger<ForumController>>();

            var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
            _userManagerMock = new Mock<UserManager<ApplicationUser>>(userStoreMock.Object, null, null, null, null, null, null, null, null);

            _controller = new ForumController(_forumRepositoryMock.Object, _userManagerMock.Object, _loggerMock.Object);
        }

        [Fact]
        public async Task GetAllForums_ReturnsOkResult_WithForums()
        {
            // Arrange
            var forums = new List<Forum>
            {
                new Forum { Id = Guid.NewGuid(), Name = "Forum 1", Description = "Description 1" },
                new Forum { Id = Guid.NewGuid(), Name = "Forum 2", Description = "Description 2" }
            };

            _forumRepositoryMock.Setup(repo => repo.GetAllForums()).ReturnsAsync(forums);

            // Act
            var result = await _controller.GetAllForums();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<List<Forum>>(okResult.Value);
            Assert.Equal(2, returnValue.Count);
        }

        [Fact]
        public async Task GetAllForums_ReturnsNoContent_WhenForumsIsNull()
        {
            // Arrange
            _forumRepositoryMock.Setup(repo => repo.GetAllForums()).ReturnsAsync((List<Forum>?)null);

            // Act
            var result = await _controller.GetAllForums();

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task GetAllForums_ReturnsBadRequest_WhenExceptionIsThrown()
        {
            // Arrange
            _forumRepositoryMock.Setup(repo => repo.GetAllForums()).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.GetAllForums();

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task GetAllForums_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            _forumRepositoryMock.Setup(repo => repo.GetAllForums()).ThrowsAsync(new Exception("Error"));

            // Act
            await _controller.GetAllForums();

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    It.Is<LogLevel>(logLevel => logLevel == LogLevel.Error),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error GetAllForums")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }
        //getUserForums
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
        public async Task GetUsersForums_ReturnsOkResult_WithForums()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail); 

            var user = new ApplicationUser
            {
                Email = userEmail,
                LikedAgoras = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() }
            };

            var usersForums = new List<ReturnUserForums>
            {
                 new ReturnUserForums { ForumId = Guid.NewGuid(), ForumName = "Forum 1" },
                 new ReturnUserForums { ForumId = Guid.NewGuid(), ForumName = "Forum 2" }
            };

            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ReturnsAsync(user);
            _forumRepositoryMock.Setup(repo => repo.ReturnUserForums(It.IsAny<Guid[]>())).ReturnsAsync(usersForums);

            // Act
            var result = await _controller.GetUsersForums();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<List<ReturnUserForums>>(okResult.Value);
            Assert.Equal(2, returnValue.Count);
        }

        [Fact]
        public async Task GetUsersForums_ReturnsOkResult_WithEmptyList_WhenUserHasNoForums()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var user = new ApplicationUser { Email = userEmail, LikedAgoras = new List<Guid>() };
            var forums = new List<ReturnUserForums>(); // Pusta lista

            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ReturnsAsync(user);
            _forumRepositoryMock.Setup(repo => repo.ReturnUserForums(It.IsAny<Guid[]>())).ReturnsAsync(forums);

            // Act
            var result = await _controller.GetUsersForums();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<List<ReturnUserForums>>(okResult.Value);
            Assert.Empty(returnValue);
        }

        [Fact]
        public async Task GetUsersForums_ReturnsNoContent_WhenUserDoesNotExist()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ReturnsAsync((ApplicationUser?)null);

            // Act
            var result = await _controller.GetUsersForums();

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task GetUsersForums_ReturnsBadRequest_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.GetUsersForums();

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task GetUsersForums_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.GetUsersForums();

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    It.Is<LogLevel>(logLevel => logLevel == LogLevel.Error),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error retrieving users forum")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }


        //IsInForum

        [Fact]
        public async Task IsInForum_ReturnsOkResult_WhenUserIsInForum()
        {
            // Arrange
            var userEmail = "test@example.com";
            var forumId = Guid.NewGuid();
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.CheckIfUserInForum(forumId, userEmail)).ReturnsAsync(true);

            // Act
            var result = await _controller.IsInForum(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.True((bool)okResult.Value!);
        }

        [Fact]
        public async Task IsInForum_ReturnsOkResult_WhenUserIsNotInForum()
        {
            // Arrange
            var userEmail = "test@example.com";
            var forumId = Guid.NewGuid();
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.CheckIfUserInForum(forumId, userEmail)).ReturnsAsync(false);

            // Act
            var result = await _controller.IsInForum(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.False((bool)okResult.Value!);
        }

        [Fact]
        public async Task IsInForum_ReturnsBadRequest_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            var forumId = Guid.NewGuid();
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.CheckIfUserInForum(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.IsInForum(forumId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task IsInForum_ReturnsBadRequest_WhenUserEmailIsMissing()
        {
            // Arrange – brak emaila w `HttpContext`
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext() 
            };

            var forumId = Guid.NewGuid();

            // Act
            var result = await _controller.IsInForum(forumId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("No User Name", badRequestResult.Value);
        }
        [Fact]
        public async Task IsInForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            var forumId = Guid.NewGuid();
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.CheckIfUserInForum(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.IsInForum(forumId);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains($"Forum {forumId} not found")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

        //GetSearchResoults

        [Fact]
        public async Task GetSearchResoults_ReturnsOkResult_WhenResultsExist()
        {
            // Arrange
            var searchQuery = "test";
            var searchResults = new List<GetSearchResoultsDto>
    {
        new GetSearchResoultsDto { ForumId = Guid.NewGuid(), ForumName = "Forum 1" },
        new GetSearchResoultsDto { ForumId = Guid.NewGuid(), ForumName = "Forum 2" }
    };

            _forumRepositoryMock.Setup(repo => repo.ReturnSearchResoults(searchQuery)).ReturnsAsync(searchResults);

            // Act
            var result = await _controller.GetSearchResoults(searchQuery);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<List<GetSearchResoultsDto>>(okResult.Value);
            Assert.Equal(2, returnValue.Count);
        }

        [Fact]
        public async Task GetSearchResoults_ReturnsNoContent_WhenNoResultsExist()
        {
            // Arrange
            var searchQuery = "test";
            var searchResults = new List<GetSearchResoultsDto>(); // Pusta lista

            _forumRepositoryMock.Setup(repo => repo.ReturnSearchResoults(searchQuery)).ReturnsAsync(searchResults);

            // Act
            var result = await _controller.GetSearchResoults(searchQuery);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task GetSearchResoults_ReturnsBadRequest_WhenQueryIsEmpty()
        {
            // Act
            var result = await _controller.GetSearchResoults("");

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Search query cannot be empty.", badRequestResult.Value);
        }

        [Fact]
        public async Task GetSearchResoults_ReturnsBadRequest_WhenExceptionIsThrown()
        {
            // Arrange
            var searchQuery = "test";
            _forumRepositoryMock.Setup(repo => repo.ReturnSearchResoults(searchQuery)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.GetSearchResoults(searchQuery);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Error: DB Error", badRequestResult.Value);
        }

        //GetForumById

        [Fact]
        public async Task GetForumById_ReturnsOkResult_WhenForumExists()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum" };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ReturnsAsync(forumDto);

            // Act
            var result = await _controller.GetForumById(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<GetForumDto>(okResult.Value);
            Assert.Equal(forumId, returnValue.Id);
        }

        [Fact]
        public async Task GetForumById_ReturnsNotFound_WhenForumDoesNotExist()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ThrowsAsync(new KeyNotFoundException("Forum not found"));

            // Act
            var result = await _controller.GetForumById(forumId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Forum not found", notFoundResult.Value);
        }

        [Fact]
        public async Task GetForumById_ReturnsBadRequest_WhenExceptionIsThrown()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.GetForumById(forumId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Error: DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task GetForumById_ReturnsOkResult_WhenUserNotLoggedIn()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            SetupHttpContext(""); 

            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum" };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, "-")).ReturnsAsync(forumDto);

            // Act
            var result = await _controller.GetForumById(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<GetForumDto>(okResult.Value);
            Assert.Equal(forumId, returnValue.Id);
        }

        [Fact]
        public async Task GetForumById_LogsWarning_WhenForumNotFound()
        {
            // Arrange
            var forumId = Guid.NewGuid();
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ReturnsAsync((GetForumDto)null);

            // Act
            await _controller.GetForumById(forumId);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    It.Is<LogLevel>(logLevel => logLevel == LogLevel.Warning),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains($"Forum o ID {forumId} nie znalezione.")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

        //CreateNewForum

        [Fact]
        public async Task CreateNewForum_ReturnsOkResult_WhenForumIsCreated()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addForumDto = new AddForumDto { Name = "New Forum", Description = "Test forum" };
            var createdForum = new Forum { Id = Guid.NewGuid(), Name = "New Forum", Description = "Test forum", CreatedByUserId = userEmail };

            _forumRepositoryMock.Setup(repo => repo.CreateForum(It.IsAny<Forum>())).ReturnsAsync(createdForum);

            // Act
            var result = await _controller.CreateNewForum(addForumDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<Forum>(okResult.Value);
            Assert.Equal("New Forum", returnValue.Name);
        }

        [Fact]
        public async Task CreateNewForum_ReturnsBadRequest_WhenDtoIsInvalid()
        {
            // Arrange
            SetupHttpContext("test@example.com");
            var invalidDto = new AddForumDto { Name = "", Description = "" }; 

            // Act
            var result = await _controller.CreateNewForum(invalidDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Forum name and description are required.", badRequestResult.Value);
        }

        [Fact]
        public async Task CreateNewForum_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); 
            var addForumDto = new AddForumDto { Name = "New Forum", Description = "Test forum" };

            // Act
            var result = await _controller.CreateNewForum(addForumDto);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User not authenticated.", unauthorizedResult.Value);
        }

        [Fact]
        public async Task CreateNewForum_ReturnsNotFound_WhenUserDoesNotExist()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addForumDto = new AddForumDto { Name = "New Forum", Description = "Test forum" };

            _forumRepositoryMock.Setup(repo => repo.CreateForum(It.IsAny<Forum>())).ThrowsAsync(new KeyNotFoundException("User not found"));

            // Act
            var result = await _controller.CreateNewForum(addForumDto);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("User not found.", notFoundResult.Value);
        }

        [Fact]
        public async Task CreateNewForum_ReturnsBadRequest_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addForumDto = new AddForumDto { Name = "New Forum", Description = "Test forum" };

            _forumRepositoryMock.Setup(repo => repo.CreateForum(It.IsAny<Forum>())).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.CreateNewForum(addForumDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("DB Error", badRequestResult.Value);
        }

        [Fact]
        public async Task CreateNewForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var addForumDto = new AddForumDto { Name = "New Forum", Description = "Test forum" };

            _forumRepositoryMock.Setup(repo => repo.CreateForum(It.IsAny<Forum>())).ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.CreateNewForum(addForumDto);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("Error while creating new forum")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }

        //DeleteForum

        [Fact]
        public async Task DeleteForum_ReturnsOk_WhenForumIsDeleted()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = userEmail };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, "none")).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.DeleteForum(forumId)).ReturnsAsync(new Forum { Id = forumId });

            // Act
            var result = await _controller.DeleteForum(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var returnValue = Assert.IsType<Forum>(okResult.Value);
            Assert.Equal(forumId, returnValue.Id);
        }

        [Fact]
        public async Task DeleteForum_ReturnsNotFound_WhenForumDoesNotExist()
        {
            // Arrange
            SetupHttpContext("owner@example.com");
            var forumId = Guid.NewGuid();

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, "none")).ReturnsAsync((GetForumDto)null);

            // Act
            var result = await _controller.DeleteForum(forumId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Forum not found.", notFoundResult.Value);
        }

        [Fact]
        public async Task DeleteForum_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); 
            var forumId = Guid.NewGuid();

            // Act
            var result = await _controller.DeleteForum(forumId);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User not authenticated.", unauthorizedResult.Value);
        }

        [Fact]
        public async Task DeleteForum_ReturnsForbidden_WhenUserIsNotOwner()
        {
            // Arrange
            var ownerEmail = "owner@example.com";
            var attackerEmail = "attacker@example.com";
            SetupHttpContext(attackerEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = ownerEmail };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, "none")).ReturnsAsync(forumDto); 

            // Act
            var result = await _controller.DeleteForum(forumId);

            // Assert
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task DeleteForum_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = userEmail };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, "none")).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.DeleteForum(forumId)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.DeleteForum(forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while deleting the forum.", serverErrorResult.Value);
        }

        [Fact]
        public async Task DeleteForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = userEmail };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, "none")).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.DeleteForum(forumId)).ThrowsAsync(new Exception("DB Error"));

            // Act
            await _controller.DeleteForum(forumId);

            // Assert
            _loggerMock.Verify(
                x => x.Log(
                    It.Is<LogLevel>(logLevel => logLevel == LogLevel.Error),
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains($"Error deleting forum {forumId}")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once
            );
        }
        //AddUserToForum

        [Fact]
        public async Task AddUserToForum_ReturnsOk_WhenUserIsAdded()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var user = new ApplicationUser { Email = userEmail, LikedAgoras = new List<Guid>() };

            _forumRepositoryMock.Setup(repo => repo.AddUserToForum(forumId, userEmail)).ReturnsAsync(userEmail);
            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ReturnsAsync(user);
            _userManagerMock.Setup(um => um.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _controller.AddUserToForum(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(userEmail, okResult.Value);
        }
        [Fact]
        public async Task AddUserToForum_ReturnsNotFound_WhenForumDoesNotExist()
        {
            // Arrange
            SetupHttpContext("test@example.com");
            var forumId = Guid.NewGuid();

            _forumRepositoryMock.Setup(repo => repo.AddUserToForum(forumId, It.IsAny<string>())).ThrowsAsync(new KeyNotFoundException());

            // Act
            var result = await _controller.AddUserToForum(forumId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Forum not found.", notFoundResult.Value);
        }
        [Fact]
        public async Task AddUserToForum_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); 

            var forumId = Guid.NewGuid();

            // Act
            var result = await _controller.AddUserToForum(forumId);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User not authenticated.", unauthorizedResult.Value);
        }
        [Fact]
        public async Task AddUserToForum_ReturnsOk_WhenUserAlreadyInForum()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var user = new ApplicationUser { Email = userEmail, LikedAgoras = new List<Guid> { forumId } };

            _forumRepositoryMock.Setup(repo => repo.AddUserToForum(forumId, userEmail)).ReturnsAsync(userEmail);
            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ReturnsAsync(user);
            _userManagerMock.Setup(um => um.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _controller.AddUserToForum(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(userEmail, okResult.Value);
        }
        [Fact]
        public async Task AddUserToForum_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();

            _forumRepositoryMock.Setup(repo => repo.AddUserToForum(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.AddUserToForum(forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while adding the user to the forum.", serverErrorResult.Value);
        }

        [Fact]
        public async Task AddUserToForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();

            _forumRepositoryMock
                .Setup(repo => repo.AddUserToForum(forumId, userEmail))
                .ThrowsAsync(new Exception("Error"));

            // Act
            var result = await _controller.AddUserToForum(forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while adding the user to the forum.", serverErrorResult.Value);

            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains($"AddUserToForum failed: {forumId}")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception, string>>((o, t) => true)
                ),
                Times.Once 
            );
        }


        // AddBannerToForum

        [Fact]
        public async Task AddBannerToForum_ReturnsOk_WhenBannerIsUpdated()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = userEmail };
            var bannerUrl = "https://example.com/banner.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.AddBannerToForum(forumId, bannerUrl)).ReturnsAsync(bannerUrl);

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(bannerUrl, okResult.Value);
        }
        [Fact]
        public async Task AddBannerToForum_ReturnsNotFound_WhenForumDoesNotExist()
        {
            // Arrange
            SetupHttpContext("owner@example.com");
            var forumId = Guid.NewGuid();
            var bannerUrl = "https://example.com/banner.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, It.IsAny<string>())).ReturnsAsync((GetForumDto)null);

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Forum not found.", notFoundResult.Value);
        }
        [Fact]
        public async Task AddBannerToForum_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); 

            var forumId = Guid.NewGuid();
            var bannerUrl = "https://example.com/banner.jpg";

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User not authenticated.", unauthorizedResult.Value);
        }
        [Fact]
        public async Task AddBannerToForum_ReturnsForbidden_WhenUserNotOwner()
        {
            // Arrange
            var ownerEmail = "owner@example.com";
            var attackerEmail = "attacker@example.com";
            SetupHttpContext(attackerEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = ownerEmail };
            var bannerUrl = "https://example.com/banner.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, attackerEmail)).ReturnsAsync(forumDto);

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task AddBannerToForum_ReturnsBadRequest_WhenBannerUrlIsEmpty()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var bannerUrl = "";

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Banner URL is required.", badRequestResult.Value);
        }

        [Fact]
        public async Task AddBannerToForum_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var bannerUrl = "https://example.com/banner.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while updating the banner.", serverErrorResult.Value);
        }

        [Fact]
        public async Task AddBannerToForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var bannerUrl = "https://example.com/banner.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.AddBannerToForum(bannerUrl, forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while updating the banner.", serverErrorResult.Value);

            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("AddBannerToForum failed")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once 
            );
        }


        // AddMinatureToForum

        [Fact]
        public async Task AddMinatureToForum_ReturnsOk_WhenMiniatureIsUpdated()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = userEmail };
            var miniatureUrl = "https://example.com/miniature.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.AddMiniatureToForum(forumId, miniatureUrl)).ReturnsAsync(miniatureUrl);

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(miniatureUrl, okResult.Value);
        }

        [Fact]
        public async Task AddMinatureToForum_ReturnsNotFound_WhenForumDoesNotExist()
        {
            // Arrange
            SetupHttpContext("owner@example.com");
            var forumId = Guid.NewGuid();
            var miniatureUrl = "https://example.com/miniature.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, It.IsAny<string>())).ReturnsAsync((GetForumDto)null);

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Forum not found.", notFoundResult.Value);
        }

        [Fact]
        public async Task AddMinatureToForum_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); 

            var forumId = Guid.NewGuid();
            var miniatureUrl = "https://example.com/miniature.jpg";

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User not authenticated.", unauthorizedResult.Value);
        }

        [Fact]
        public async Task AddMinatureToForum_ReturnsForbidden_WhenUserNotOwner()
        {
            // Arrange
            var ownerEmail = "owner@example.com";
            var attackerEmail = "attacker@example.com";
            SetupHttpContext(attackerEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = ownerEmail };
            var miniatureUrl = "https://example.com/miniature.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, attackerEmail)).ReturnsAsync(forumDto);

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task AddMinatureToForum_ReturnsBadRequest_WhenMiniatureUrlIsEmpty()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var miniatureUrl = "";

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Miniature URL is required.", badRequestResult.Value);
        }

        [Fact]
        public async Task AddMinatureToForum_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "owner@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var miniatureUrl = "https://example.com/miniature.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while updating the miniature.", serverErrorResult.Value);
        }

        [Fact]
        public async Task AddMinatureToForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "test@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var miniatureUrl = "https://example.com/miniature.jpg";

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail))
                .ReturnsAsync(new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = userEmail });

            _forumRepositoryMock.Setup(repo => repo.AddMiniatureToForum(forumId, miniatureUrl))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.AddMinatureToForum(miniatureUrl, forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while updating the miniature.", serverErrorResult.Value);

            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("AddMinatureToForum failed")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once 
            );
        }



        // RemoveUserFromForum 

        [Fact]
        public async Task RemoveUserFromForum_ReturnsOk_WhenUserIsRemoved()
        {
            // Arrange
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = "owner@example.com" };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.CheckIfUserInForum(forumId, userEmail)).ReturnsAsync(true);
            _forumRepositoryMock.Setup(repo => repo.RemoveUserFromForum(forumId, userEmail)).ReturnsAsync(userEmail);
            _userManagerMock.Setup(um => um.FindByEmailAsync(userEmail)).ReturnsAsync(new ApplicationUser());

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(userEmail, okResult.Value);
        }

        [Fact]
        public async Task RemoveUserFromForum_ReturnsNotFound_WhenForumDoesNotExist()
        {
            // Arrange
            SetupHttpContext("user@example.com");
            var forumId = Guid.NewGuid();

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, It.IsAny<string>())).ReturnsAsync((GetForumDto)null);

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Forum not found.", notFoundResult.Value);
        }

        [Fact]
        public async Task RemoveUserFromForum_ReturnsUnauthorized_WhenUserNotAuthenticated()
        {
            // Arrange
            SetupHttpContext(null); 

            var forumId = Guid.NewGuid();

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("User not authenticated.", unauthorizedResult.Value);
        }

        [Fact]
        public async Task RemoveUserFromForum_ReturnsForbidden_WhenUserIsForumOwner()
        {
            // Arrange
            var ownerEmail = "owner@example.com";
            SetupHttpContext(ownerEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = ownerEmail };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, ownerEmail)).ReturnsAsync(forumDto);

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task RemoveUserFromForum_ReturnsBadRequest_WhenUserIsNotInForum()
        {
            // Arrange
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();
            var forumDto = new GetForumDto { Id = forumId, Name = "Test Forum", CreatedByUserId = "owner@example.com" };

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ReturnsAsync(forumDto);
            _forumRepositoryMock.Setup(repo => repo.CheckIfUserInForum(forumId, userEmail)).ReturnsAsync(false);

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("User is not a member of this forum.", badRequestResult.Value);
        }


        [Fact]
        public async Task RemoveUserFromForum_ReturnsInternalServerError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail)).ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while removing the user from the forum.", serverErrorResult.Value);
        }
        [Fact]
        public async Task RemoveUserFromForum_LogsError_WhenExceptionIsThrown()
        {
            // Arrange
            var userEmail = "user@example.com";
            SetupHttpContext(userEmail);

            var forumId = Guid.NewGuid();

            _forumRepositoryMock.Setup(repo => repo.GetById(forumId, userEmail))
                .ThrowsAsync(new Exception("DB Error"));

            // Act
            var result = await _controller.RemoveUserFromForum(forumId);

            // Assert
            var serverErrorResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, serverErrorResult.StatusCode);
            Assert.Equal("An error occurred while removing the user from the forum.", serverErrorResult.Value);

            _loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((o, t) => o.ToString().Contains("RemoveUserFromForum failed")),
                    It.IsAny<Exception>(),
                    It.Is<Func<It.IsAnyType, Exception?, string>>((o, t) => true)
                ),
                Times.Once 
            );
        }
    }
}
