using Agora.Controllers;
using Agora.Data;
using Agora.Models.Dto;
using Agora.Repositories;
using FakeItEasy;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgoraTests.Controllers
{
    public class ForumControllerTest
    {
        private readonly IForumRepository _forumRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        public ForumControllerTest() 
        {
            _forumRepository = A.Fake<IForumRepository>();
            _userManager = A.Fake<UserManager<ApplicationUser>>();
        }


        [Fact]
        public async void ForumController_GetAllFurums_ReturnOk()
        {
            //Arrange
            var forums = A.Fake<ReturnAllForumsDto>();
            var controller = new ForumController(_forumRepository, _userManager);
            //Act

            var resoults = await controller.GetAllForums();
            //Assert 
            resoults.Should().NotBeNull();
            resoults.Should().BeOfType(typeof(OkObjectResult));
        }
    }
}
