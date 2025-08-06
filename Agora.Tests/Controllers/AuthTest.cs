using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Agora.Controllers;
using Agora.Models.Dto;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Agora.Data;
using Agora.Repositories;
using static System.Net.Mime.MediaTypeNames;
using System;

public class AuthControllerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<ITokenRepository> _tokenRepositoryMock;
    private readonly Mock<IImageRepository> _imageRepositoryMock;
    private readonly Mock<ILogger<Auth>> _loggerMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Auth _controller;

    public AuthControllerTests()
    {
        var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(userStoreMock.Object, null, null, null, null, null, null, null, null);
        _tokenRepositoryMock = new Mock<ITokenRepository>();
        _imageRepositoryMock = new Mock<IImageRepository>();
        _loggerMock = new Mock<ILogger<Auth>>();
        _configurationMock = new Mock<IConfiguration>();
        _configurationMock.Setup(cfg => cfg["Jwt:Key"]).Returns("ThisIsA32CharLongSecretKeyForJWT!");
        _configurationMock.Setup(cfg => cfg["Jwt:Issuer"]).Returns("test-issuer");
        _configurationMock.Setup(cfg => cfg["Jwt:Audience"]).Returns("test-audience");


        _controller = new Auth(
            _userManagerMock.Object,
            _tokenRepositoryMock.Object,
            _imageRepositoryMock.Object,
            _loggerMock.Object,
            _configurationMock.Object
        );
    }

    private void SetupHttpContextWithEmail(string email)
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
    public async Task Register_ReturnsOk_WhenRegistrationAndRoleAssignmentSucceeds()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            Email = "test@example.com",
            Username = "testuser",
            Password = "Test@1234",
            Roles = new[] { "User" }
        };

        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(x => x.AddToRolesAsync(It.IsAny<ApplicationUser>(), request.Roles))
            .ReturnsAsync(IdentityResult.Success);
        _tokenRepositoryMock.Setup(x => x.CreateJwtToken(It.IsAny<ApplicationUser>(), request.Roles.ToList()))
            .Returns("fake-jwt-token");

        // Act
        var result = await _controller.Register(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<LoginResponseDto>(okResult.Value);
        Assert.Equal("fake-jwt-token", response.JwtToken);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenUserCreationFails()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            Email = "fail@example.com",
            Username = "failuser",
            Password = "Invalid123",
            Roles = new[] { "User" }
        };

        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Failed());

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Something Wrong", badRequest.Value);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenAddToRolesFails()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            Email = "test@example.com",
            Username = "testuser",
            Password = "Test@1234",
            Roles = new[] { "User" }
        };

        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(x => x.AddToRolesAsync(It.IsAny<ApplicationUser>(), request.Roles))
            .ReturnsAsync(IdentityResult.Failed());

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Something Wrong", badRequest.Value);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenRolesAreEmpty()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            Email = "test@example.com",
            Username = "testuser",
            Password = "Test@1234",
            Roles = null
        };

        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Something Wrong", badRequest.Value);
    }

    [Fact]
    public async Task Login_ReturnsOk_WhenCredentialsAreValid()
    {
        // Arrange
        var loginDto = new LoginRequestDto
        {
            Email = "user@example.com",
            Password = "Password123!"
        };

        var user = new ApplicationUser
        {
            Email = loginDto.Email,
            UserName = "user"
        };

        _userManagerMock.Setup(x => x.FindByEmailAsync(loginDto.Email))
            .ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, loginDto.Password))
            .ReturnsAsync(true);
        _tokenRepositoryMock.Setup(x => x.GenerateRefreshTokenAsync(user))
            .ReturnsAsync("fake-refresh-token");

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<LoginResponseDto>(okResult.Value);
        Assert.NotNull(response.JwtToken);
        Assert.Equal("fake-refresh-token", response.RefreshToken);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenUserNotFound()
    {
        // Arrange
        var loginDto = new LoginRequestDto
        {
            Email = "notfound@example.com",
            Password = "Password123!"
        };

        _userManagerMock.Setup(x => x.FindByEmailAsync(loginDto.Email))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Equal("Invalid email or password.", unauthorized.Value);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenPasswordIsIncorrect()
    {
        // Arrange
        var loginDto = new LoginRequestDto
        {
            Email = "user@example.com",
            Password = "WrongPassword"
        };

        var user = new ApplicationUser
        {
            Email = loginDto.Email
        };

        _userManagerMock.Setup(x => x.FindByEmailAsync(loginDto.Email))
            .ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, loginDto.Password))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Equal("Invalid email or password.", unauthorized.Value);
    }
    [Fact]
    public async Task GetUserInfo_ReturnsOk_WhenUserAndImageExist()
    {
        var email = "test@example.com";
        var user = new ApplicationUser { Email = email, UserName = "testuser", ImageId = Guid.NewGuid() };
        var image = new Agora.Models.Domain.Image { FilePath = "https://cdn/test.jpg" };

        SetupHttpContextWithEmail(email);
        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);
        _imageRepositoryMock.Setup(x => x.GetImageAsync(user.ImageId.Value)).ReturnsAsync(image);

        var result = await _controller.GetUserInfo();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var userInfo = Assert.IsType<UserInfoDto>(okResult.Value);
        Assert.Equal("testuser", userInfo.Name);
        Assert.Equal(email, userInfo.Email);
        Assert.Equal(image.FilePath, userInfo.Image);
    }

    [Fact]
    public async Task GetUserInfo_ReturnsOk_WhenUserExistsWithoutImage()
    {
        var email = "test@example.com";
        var user = new ApplicationUser { Email = email, UserName = "testuser", ImageId = null };

        SetupHttpContextWithEmail(email);
        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);

        var result = await _controller.GetUserInfo();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var userInfo = Assert.IsType<UserInfoDto>(okResult.Value);
        Assert.Equal("testuser", userInfo.Name);
        Assert.Equal(email, userInfo.Email);
        Assert.Equal("", userInfo.Image);
    }

    [Fact]
    public async Task GetUserInfo_ReturnsBadRequest_WhenUserNotFound()
    {
        var email = "notfound@example.com";
        SetupHttpContextWithEmail(email);
        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync((ApplicationUser)null);

        var result = await _controller.GetUserInfo();

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("No User", badRequest.Value);
    }

    [Fact]
    public async Task GetUserInfo_ReturnsUnauthorized_WhenEmailClaimMissing()
    {
        // Arrange
        var identity = new ClaimsIdentity(); // brak claimów
        var userPrincipal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = userPrincipal }
        };

        // Act
        var result = await _controller.GetUserInfo();

        // Assert
        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Equal("Missing email claim", unauthorized.Value);
    }

    [Fact]
    public async Task ChangeUserEmail_ReturnsOk_WhenSuccess()
    {
        // Arrange
        var email = "old@example.com";
        var newEmail = "new@example.com";
        var user = new ApplicationUser { Email = email };

        SetupHttpContextWithEmail(email);

        _userManagerMock.Setup(m => m.FindByEmailAsync(email)).ReturnsAsync(user);
        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, "password")).ReturnsAsync(true);
        _userManagerMock.Setup(m => m.GenerateChangeEmailTokenAsync(user, newEmail)).ReturnsAsync("token");
        _userManagerMock.Setup(m => m.ChangeEmailAsync(user, newEmail, "token")).ReturnsAsync(IdentityResult.Success);
        _userManagerMock.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "User" });
        _tokenRepositoryMock.Setup(t => t.CreateJwtToken(user, It.IsAny<List<string>>())).Returns("new-jwt-token");

        var dto = new LoginRequestDto { Email = newEmail, Password = "password" };

        // Act
        var result = await _controller.ChangeUserEmail(dto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<LoginResponseDto>(okResult.Value);
        Assert.Equal("new-jwt-token", response.JwtToken);
    }

    [Fact]
    public async Task ChangeUserEmail_ReturnsBadRequest_WhenUserNotFound()
    {
        SetupHttpContextWithEmail("missing@example.com");

        _userManagerMock.Setup(x => x.FindByEmailAsync("missing@example.com")).ReturnsAsync((ApplicationUser?)null);

        var result = await _controller.ChangeUserEmail(new LoginRequestDto { Email = "new@example.com", Password = "password" });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("No User", badRequest.Value);
    }

    [Fact]
    public async Task ChangeUserEmail_ReturnsBadRequest_WhenPasswordInvalid()
    {
        var user = new ApplicationUser { Email = "old@example.com" };
        SetupHttpContextWithEmail("old@example.com");

        _userManagerMock.Setup(x => x.FindByEmailAsync("old@example.com")).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "wrongpass")).ReturnsAsync(false);

        var result = await _controller.ChangeUserEmail(new LoginRequestDto { Email = "new@example.com", Password = "wrongpass" });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Incorect Password or Email", badRequest.Value);
    }

    [Fact]
    public async Task ChangeUserEmail_ReturnsBadRequest_WhenChangeFails()
    {
        var user = new ApplicationUser { Email = "old@example.com" };
        SetupHttpContextWithEmail("old@example.com");

        _userManagerMock.Setup(x => x.FindByEmailAsync("old@example.com")).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "password")).ReturnsAsync(true);
        _userManagerMock.Setup(x => x.GenerateChangeEmailTokenAsync(user, "new@example.com")).ReturnsAsync("token");
        _userManagerMock.Setup(x => x.ChangeEmailAsync(user, "new@example.com", "token")).ReturnsAsync(IdentityResult.Failed());

        var result = await _controller.ChangeUserEmail(new LoginRequestDto { Email = "new@example.com", Password = "password" });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Error updating email", badRequest.Value);
    }

    [Fact]
    public async Task ChangePassword_ReturnsOk_WhenPasswordChangedSuccessfully()
    {
        // Arrange
        var email = "user@example.com";
        var user = new ApplicationUser { Email = email };

        SetupHttpContextWithEmail(email);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "oldPass")).ReturnsAsync(true);
        _userManagerMock.Setup(x => x.ChangePasswordAsync(user, "oldPass", "newPass")).ReturnsAsync(IdentityResult.Success);

        var dto = new PasswordChangeDTO { oldPassword = "oldPass", newPassword = "newPass" };

        // Act
        var result = await _controller.ChangePassword(dto);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Password Changed", ok.Value);
    }

    [Fact]
    public async Task ChangePassword_ReturnsBadRequest_WhenPasswordChangeFails()
    {
        // Arrange
        var email = "user@example.com";
        var user = new ApplicationUser { Email = email };

        SetupHttpContextWithEmail(email);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "oldPass")).ReturnsAsync(true);
        _userManagerMock.Setup(x => x.ChangePasswordAsync(user, "oldPass", "newPass")).ReturnsAsync(IdentityResult.Failed());

        var dto = new PasswordChangeDTO { oldPassword = "oldPass", newPassword = "newPass" };

        // Act
        var result = await _controller.ChangePassword(dto);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Error updating password", badRequest.Value);
    }

    [Fact]
    public async Task ChangePassword_ReturnsBadRequest_WhenIncorrectOldPassword()
    {
        // Arrange
        var email = "user@example.com";
        var user = new ApplicationUser { Email = email };

        SetupHttpContextWithEmail(email);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "oldPass")).ReturnsAsync(false);

        var dto = new PasswordChangeDTO { oldPassword = "oldPass", newPassword = "newPass" };

        // Act
        var result = await _controller.ChangePassword(dto);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Incorect Password", badRequest.Value);
    }

    [Fact]
    public async Task ChangePassword_ReturnsBadRequest_WhenUserNotFound()
    {
        // Arrange
        var email = "user@example.com";

        SetupHttpContextWithEmail(email);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync((ApplicationUser)null);

        var dto = new PasswordChangeDTO { oldPassword = "oldPass", newPassword = "newPass" };

        // Act
        var result = await _controller.ChangePassword(dto);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Incorect Password", badRequest.Value);
    }
    [Fact]
    public async Task Register_LogsError_WhenRegistrationFails()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            Email = "fail@example.com",
            Username = "failuser",
            Password = "Invalid123",
            Roles = new[] { "User" }
        };
        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Failed());

        // Act
        await _controller.Register(request);

        // Assert
        _loggerMock.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Register error")),
            It.IsAny<Exception>(),
            (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task GetUserInfo_LogsError_WhenEmailClaimMissing()
    {
        // Arrange
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) }
        };

        // Act
        await _controller.GetUserInfo();

        // Assert
        _loggerMock.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Missing email claim")),
            It.IsAny<Exception>(),
            (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task ChangeUserEmail_LogsError_WhenUserNotFound()
    {
        // Arrange
        SetupHttpContextWithEmail("missing@example.com");
        _userManagerMock.Setup(x => x.FindByEmailAsync("missing@example.com"))
            .ReturnsAsync((ApplicationUser)null);

        // Act
        await _controller.ChangeUserEmail(new LoginRequestDto { Email = "new@example.com", Password = "password" });

        // Assert
        _loggerMock.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("No User")),
            It.IsAny<Exception>(),
            (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Fact]
    public async Task ChangePassword_LogsError_WhenIncorrectPassword()
    {
        // Arrange
        var email = "user@example.com";
        var user = new ApplicationUser { Email = email };
        SetupHttpContextWithEmail(email);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email)).ReturnsAsync(user);
        _userManagerMock.Setup(x => x.CheckPasswordAsync(user, "wrongpass")).ReturnsAsync(false);

        var dto = new PasswordChangeDTO { oldPassword = "wrongpass", newPassword = "newpass" };

        // Act
        await _controller.ChangePassword(dto);

        // Assert
        _loggerMock.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Incorect Password")),
            It.IsAny<Exception>(),
            (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }
}
