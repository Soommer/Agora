using Xunit;
using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Agora.Controllers;
using Agora.Models.Dto;
using Agora.Data;
using Agora.Models.Domain;
using Agora.Repositories;
using System.IO;
using System.Threading.Tasks;
using System;
using static System.Net.Mime.MediaTypeNames;
using System.Collections.Generic;

public class ImageControllerTests
{
    private readonly Mock<IImageRepository> _imageRepositoryMock = new();
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<IPostRepository> _postRepositoryMock = new();
    private readonly Mock<ILogger<ImageController>> _loggerMock = new();
    private readonly ImageController _controller;

    public ImageControllerTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(store.Object, null, null, null, null, null, null, null, null);

        _controller = new ImageController(_imageRepositoryMock.Object, _userManagerMock.Object, _postRepositoryMock.Object, _loggerMock.Object);
    }

    private void SetupHttpContext(string email)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Email, email)
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task UploadUserImage_ReturnsBadRequest_WhenUserNotFound()
    {
        SetupHttpContext("test@example.com");
        _userManagerMock.Setup(x => x.FindByNameAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser)null);

        var dto = new ImageUploadRequestDto();

        var result = await _controller.UploadUserImage(dto);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("No User Found", badRequest.Value);
    }

    [Fact]
    public async Task UploadUserImage_ReturnsBadRequest_WhenDeleteFails()
    {
        // Arrange
        SetupHttpContext("test@example.com");
        var user = new ApplicationUser { ImageId = Guid.NewGuid() };

        _userManagerMock.Setup(x => x.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync(user);
        _imageRepositoryMock.Setup(x => x.DeleteImage(It.IsAny<Guid>())).ThrowsAsync(new Exception("Delete failed"));

        var dto = CreateValidImageDto();

        // Act
        var result = await _controller.UploadUserImage(dto);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Delete failed", badRequest.Value);
    }

    [Fact]
    public async Task UploadUserImage_ReturnsBadRequest_WhenInvalidFile()
    {
        SetupHttpContext("test@example.com");
        var user = new ApplicationUser();

        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("badfile.exe");
        fileMock.Setup(f => f.Length).Returns(1024);

        _userManagerMock.Setup(x => x.FindByNameAsync(It.IsAny<string>())).ReturnsAsync(user);

        var dto = new ImageUploadRequestDto { File = fileMock.Object };

        var result = await _controller.UploadUserImage(dto);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UploadUserImage_ReturnsOk_WhenValid()
    {
        // Arrange
        SetupHttpContext("test@example.com");
        var user = new ApplicationUser();

        var image = new Agora.Models.Domain.Image { id = Guid.NewGuid() };
        _userManagerMock.Setup(x => x.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync(user);
        _imageRepositoryMock.Setup(x => x.Upload(It.IsAny<Agora.Models.Domain.Image>())).ReturnsAsync(image);
        _userManagerMock.Setup(x => x.UpdateAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var dto = CreateValidImageDto();

        // Act
        var result = await _controller.UploadUserImage(dto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<Agora.Models.Domain.Image>(okResult.Value);
    }

    private ImageUploadRequestDto CreateValidImageDto()
    {
        var fileMock = new Mock<IFormFile>();
        var content = "Fake file content";
        var fileName = "test.jpg";
        var ms = new MemoryStream();
        var writer = new StreamWriter(ms);
        writer.Write(content);
        writer.Flush();
        ms.Position = 0;

        fileMock.Setup(f => f.OpenReadStream()).Returns(ms);
        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.Length).Returns(ms.Length);
        fileMock.Setup(f => f.ContentType).Returns("image/jpeg");

        return new ImageUploadRequestDto
        {
            File = fileMock.Object,
            ImageType = "profile",
            FileDescryption = "Test image",
            FileName = fileName
        };
    }

    [Fact]
    public async Task UploadUserImage_ReturnsOk_WhenUploadIsSuccessful()
    {
        var email = "test@example.com";
        SetupHttpContext(email);

        var dto = CreateValidImageDto();
        var postId = Guid.NewGuid();
        var uploadedImage = new Agora.Models.Domain.Image { id = Guid.NewGuid(), UserEmail = email };
        var updatedPost = new Post { Id = postId };

        _imageRepositoryMock.Setup(repo => repo.Upload(It.IsAny<Agora.Models.Domain.Image>())).ReturnsAsync(uploadedImage);
        _postRepositoryMock.Setup(repo => repo.AddImage(postId, uploadedImage.id)).ReturnsAsync(updatedPost);

        var result = await _controller.UploadUserImage(postId, dto);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(updatedPost, okResult.Value);
    }

    [Fact]
    public async Task UploadUserImage_ReturnsBadRequest_WhenModelStateIsInvalid()
    {
        SetupHttpContext("test@example.com");
        var dto = CreateValidImageDto();
        _controller.ModelState.AddModelError("file", "Invalid");

        var result = await _controller.UploadUserImage(Guid.NewGuid(), dto);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UploadUserImage_ReturnsBadRequest_WhenExceptionThrown()
    {
        SetupHttpContext("test@example.com");
        var dto = CreateValidImageDto();

        _imageRepositoryMock.Setup(repo => repo.Upload(It.IsAny<Agora.Models.Domain.Image>())).ThrowsAsync(new Exception("upload failed"));

        var result = await _controller.UploadUserImage(Guid.NewGuid(), dto);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("upload failed", badRequest.Value);
    }

    [Fact]
    public async Task UploadUserImage_ReturnsUnauthorized_WhenNoEmailClaim()
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var dto = CreateValidImageDto();

        await Assert.ThrowsAsync<InvalidOperationException>(() => _controller.UploadUserImage(Guid.NewGuid(), dto));
    }
    [Fact]
    public async Task UploadImage_ReturnsOk_WhenUploadSuccessful()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        var dto = CreateValidImageDto();

        _imageRepositoryMock.Setup(repo => repo.Upload(It.IsAny<Agora.Models.Domain.Image>()))
            .ReturnsAsync(new Agora.Models.Domain.Image { id = Guid.NewGuid() });

        // Act
        var result = await _controller.UploadImage(dto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<Agora.Models.Domain.Image>(okResult.Value);
    }

    [Fact]
    public async Task UploadImage_ReturnsBadRequest_WhenModelStateInvalid()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        var dto = CreateValidImageDto();
        _controller.ModelState.AddModelError("file", "Invalid file");

        // Act
        var result = await _controller.UploadImage(dto);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UploadImage_ReturnsBadRequest_WhenUploadFails()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        var dto = CreateValidImageDto();

        _imageRepositoryMock.Setup(repo => repo.Upload(It.IsAny<Agora.Models.Domain.Image>()))
            .ThrowsAsync(new Exception("Upload failed"));

        // Act
        var result = await _controller.UploadImage(dto);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Upload failed", badRequest.Value);
    }

    [Fact]
    public async Task UploadImage_ThrowsException_WhenUserNotAuthenticated()
    {
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var dto = CreateValidImageDto();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _controller.UploadImage(dto));
    }
    [Fact]
    public async Task GetSingleImage_ReturnsOk_WhenImageFound()
    {
        // Arrange
        var imageId = Guid.NewGuid();
        var imagePath = "/images/test.jpg";

        _imageRepositoryMock.Setup(repo => repo.ReturnImageRouteAsync(imageId))
            .ReturnsAsync(imagePath);

        // Act
        var result = await _controller.GetSingleImage(imageId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnDto = Assert.IsType<ReturnImageDto>(okResult.Value);
        Assert.Equal(imagePath, returnDto.ImagePath);
    }

    [Fact]
    public async Task GetSingleImage_ReturnsBadRequest_WhenExceptionThrown()
    {
        // Arrange
        var imageId = Guid.NewGuid();

        _imageRepositoryMock.Setup(repo => repo.ReturnImageRouteAsync(imageId))
            .ThrowsAsync(new Exception("Database failure"));

        // Act
        var result = await _controller.GetSingleImage(imageId);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Database failure", badRequest.Value);
    }
    [Fact]
    public async Task GetProfileImages_ReturnsBadRequest_WhenEmailsIsNull()
    {
        // Arrange
        List<string> emails = null;

        // Act
        var result = await _controller.GetProfileImages(emails);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("No emails provided.", badRequest.Value);
    }

    [Fact]
    public async Task GetProfileImages_ReturnsBadRequest_WhenEmailsIsEmpty()
    {
        // Arrange
        var emails = new List<string>();

        // Act
        var result = await _controller.GetProfileImages(emails);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("No emails provided.", badRequest.Value);
    }

    [Fact]
    public async Task GetProfileImages_ReturnsOk_WhenImagesFound()
    {
        // Arrange
        var emails = new List<string> { "user1@example.com", "user2@example.com" };
        var imagePaths = new[] { "/images/u1.jpg", "/images/u2.jpg" };

        _imageRepositoryMock.Setup(repo => repo.ReturnImageByEmailAsync(It.IsAny<string[]>()))
                      .ReturnsAsync(imagePaths);

        // Act
        var result = await _controller.GetProfileImages(emails);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedImages = Assert.IsType<string[]>(okResult.Value);
        Assert.Equal(2, returnedImages.Length);
    }

    [Fact]
    public async Task GetProfileImages_ReturnsBadRequest_WhenExceptionThrown()
    {
        // Arrange
        var emails = new List<string> { "user1@example.com" };

        _imageRepositoryMock.Setup(repo => repo.ReturnImageByEmailAsync(It.IsAny<string[]>()))
                      .ThrowsAsync(new Exception("Something failed"));

        // Act
        var result = await _controller.GetProfileImages(emails);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Something failed", badRequest.Value);
    }
    [Fact]
    public async Task ReturnImagesByCategory_ReturnsOk_WithImageList()
    {
        // Arrange
        var category = "nature";
        var expectedImages = new List<Agora.Models.Domain.Image>
    {
        new Agora.Models.Domain.Image { FileName = "img1.jpg", ImageType = "nature" },
        new Agora.Models.Domain.Image { FileName = "img2.jpg", ImageType = "nature" }
    };

        _imageRepositoryMock.Setup(repo => repo.ReturnImagesByCategory(category))
            .ReturnsAsync(expectedImages);

        // Act
        var result = await _controller.ReturnImagesByCategory(category);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedImages = Assert.IsAssignableFrom<List<Agora.Models.Domain.Image>>(okResult.Value);
        Assert.Equal(2, returnedImages.Count);
    }

    [Fact]
    public async Task ReturnImagesByCategory_ReturnsBadRequest_WhenExceptionThrown()
    {
        // Arrange
        var category = "errorCategory";
        _imageRepositoryMock.Setup(repo => repo.ReturnImagesByCategory(category))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller.ReturnImagesByCategory(category);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Database error", badRequest.Value);
    }

    [Fact]
    public async Task UploadUserImage_LogsError_WhenUserNotFound()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        _userManagerMock.Setup(x => x.FindByNameAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser)null);

        var dto = CreateValidImageDto();
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.UploadUserImage(dto);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("No User found")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task UploadUserImage_LogsError_WhenDeleteFails()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        var user = new ApplicationUser { ImageId = Guid.NewGuid() };

        _userManagerMock.Setup(x => x.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync(user);
        _imageRepositoryMock.Setup(x => x.DeleteImage(It.IsAny<Guid>())).ThrowsAsync(new Exception("delete fail"));

        var dto = CreateValidImageDto();

        // Act
        await _controller.UploadUserImage(dto);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error UploadUserImage")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task UploadImage_LogsError_WhenModelStateInvalid()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        var dto = CreateValidImageDto();
        _controller.ModelState.AddModelError("file", "Invalid");
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.UploadImage(dto);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Bad ModelState")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task UploadImage_LogsError_WhenUploadFails()
    {
        // Arrange
        SetupHttpContext("user@example.com");
        var dto = CreateValidImageDto();
        _imageRepositoryMock.Setup(x => x.Upload(It.IsAny<Agora.Models.Domain.Image>())).ThrowsAsync(new Exception("upload fail"));
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.UploadImage(dto);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error UploadImage")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task GetSingleImage_LogsError_WhenFails()
    {
        // Arrange
        var id = Guid.NewGuid();
        _imageRepositoryMock.Setup(x => x.ReturnImageRouteAsync(id)).ThrowsAsync(new Exception("fail"));
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.GetSingleImage(id);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error GetSingleImage")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task GetProfileImages_LogsError_WhenEmailsNull()
    {
        // Arrange
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.GetProfileImages(null);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("No email provided")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task GetProfileImages_LogsError_WhenRepoThrows()
    {
        // Arrange
        var emails = new List<string> { "user@example.com" };
        _imageRepositoryMock.Setup(x => x.ReturnImageByEmailAsync(It.IsAny<string[]>())).ThrowsAsync(new Exception("repo fail"));
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.GetProfileImages(emails);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error GetProfileImages")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task ReturnImagesByCategory_LogsError_WhenRepoThrows()
    {
        // Arrange
        var category = "example";
        _imageRepositoryMock.Setup(x => x.ReturnImagesByCategory(category)).ThrowsAsync(new Exception("repo fail"));
        _loggerMock.Invocations.Clear();

        // Act
        await _controller.ReturnImagesByCategory(category);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error ReturnImagesByCategory")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

}
