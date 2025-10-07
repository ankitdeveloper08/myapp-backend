
using System.Security.Claims;
using API.Data;
using API.DTO;
using API.Entites;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    [Authorize]
    public class UsersController : BaseApiController
    {

        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        // public IUserRepository UserRepository { get; }
        private readonly IPhotoService _photoService;
        private readonly ILikeRepository likeRepository;

        public UsersController(IUserRepository userRepository, IMapper mapper, IPhotoService photoService, ILikeRepository likeRepository)
        {
            _photoService = photoService;
            this.likeRepository = likeRepository;
            _userRepository = userRepository;
            _mapper = mapper;

        }
        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<PagedList<MemberDto>>> GetUsers([FromQuery]UserParams userParams)
        {
            var users = await _userRepository.GetMembersAsync(userParams);
            users = await likeRepository.AssignLikes(users, int.Parse(User.GetUserId()));
            Response.AddPaginationHeader(new PaginationHeader(users.CurrentPage, users.PageSize, users.TotalCount,users.TotalPages));
            
            // return Ok (users);
            return Ok(new {
                users = users,
                pagination = new PaginationHeader(users.CurrentPage, users.PageSize, users.TotalCount,users.TotalPages)
            });

           

        }
        [HttpGet("{username}")]
        public async Task<ActionResult<MemberDto>> GetUser(string username)
        {
            return await _userRepository.GetMemberAsync(username);

        }
        //[HttpDelete("{id}")]
        //     public async Task<ActionResult> DeleteUser(int id)
        //     {
        //         var deleteUser = await _context.Users.FindAsync(id);
        //         if(deleteUser == null)
        //         {
        //             return NotFound("User Not Found!");
        //         }
        //         _context.Users.Remove(deleteUser);
        //         await _context.SaveChangesAsync();
        //         return Ok("User Deleted");
        //     }
        //     [HttpPut("{id}")]
        //     public async Task<ActionResult> UpdateUser(int id, AppUser userToUpdate)
        //     {
        //         var updateUser = await _context.Users.FindAsync(id);
        //         if(updateUser == null)
        //         {
        //             return NotFound("User Not Found!");
        //         }
        //         updateUser.UserName =  userToUpdate.UserName;
        //         await _context.SaveChangesAsync();
        //         return Ok("User Updated");

        //     }
        //    [HttpPost]
        //     public async Task<ActionResult> PostUser(AppUser user)
        //     {
        //         _context.Add(user);
        //         await _context.SaveChangesAsync();
        //         return Ok("User Added");

        //     }
        [HttpPut]
        public async Task<ActionResult> UpdateUser(MemberUpdateDto memberUpdateDto)
        {
            var user = await _userRepository.GetUserByUsernameAsync(User.GetUsername());
            if (user == null) return NotFound();
            _mapper.Map(memberUpdateDto, user);
            if (await _userRepository.SaveAllAsync()) return NoContent();
            return BadRequest("Failed to update user");

        }
        [HttpPost("add-photo")]
        public async Task<ActionResult<PhotoDto>> AddPhoto(IFormFile file)
        {
            var user = await _userRepository.GetUserByUsernameAsync(User.GetUsername());
            if (user == null) return NotFound();
            var result = await _photoService.AddPhotoAsync(file);
            if (result.Error != null) return BadRequest(result.Error.Message);
            var photo = new Photo
            {
                Url = result.SecureUrl.AbsoluteUri,
                PublicId = result.PublicId
            };

            if (user.Photos.Count == 0) photo.IsMain = true;
            user.Photos.Add(photo);
            if (await _userRepository.SaveAllAsync()) return _mapper.Map<PhotoDto>(photo);
            return BadRequest("Problem adding photo");

        }
        [HttpPut("set-main-photo/{photoId}")]
        public async Task<ActionResult> SetMainPhoto(int photoId)
        {
            var user = await _userRepository.GetUserByUsernameAsync(User.GetUsername());
            if (user == null) return NotFound();
            var photo = user.Photos.FirstOrDefault(x => x.Id == photoId);
            if (photo == null) return NotFound();
            if (photo.IsMain) return BadRequest("this is already your msin photo");

            var currentMain = user.Photos.FirstOrDefault(x => x.IsMain);
            if (currentMain != null) currentMain.IsMain = false;
            photo.IsMain = true; 

            if ( await _userRepository.SaveAllAsync()) return NoContent();

            return BadRequest("Problem setting the main photo");


        }
        [HttpDelete("delete-photo/{photoId}")]
         public async Task<ActionResult> DeletePhoto(int photoId)
         {
            var user = await _userRepository.GetUserByUsernameAsync(User.GetUsername());

            var photo = user.Photos.FirstOrDefault(x => x.Id == photoId);
            if (photo == null) return NotFound();
            if (photo.IsMain) return BadRequest("You can not delete your main photo");
            if(photo.PublicId != null)
            {
                var result = await _photoService.DeletePhotoAsync(photo.PublicId);
                if (result.Error != null) return BadRequest (result.Error.Message);
            }
            user.Photos.Remove(photo);
            if (await _userRepository.SaveAllAsync()) return Ok();
            
            return BadRequest("Problem deleting photo");
         }
    }


}