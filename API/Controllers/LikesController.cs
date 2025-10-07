

using API.DTO;
using API.Entites;
using API.Extensions;
using API.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    public class LikesController : BaseApiController
    {
        private readonly IUserRepository _userRepository;
        private readonly ILikeRepository _likesRepository;
        public LikesController(IUserRepository userRepository, ILikeRepository likeRepository)
        {
            _userRepository = userRepository;
            _likesRepository = likeRepository;
            
        }

        [HttpPost("{username}")]

        public async Task<ActionResult> AddLike(string username)
        {
            var sourceUserId = User.GetUserId();
            var likedUser = await _userRepository.GetUserByUsernameAsync(username);
            var sourceUser = await _likesRepository.GetUserWithLikes(int.Parse(sourceUserId));

            if(likedUser == null) return NotFound();

            if(sourceUser.UserName == username) return BadRequest("You can not like yourself");

            var userLike = await _likesRepository.GetUserLike((int.Parse(sourceUserId)), likedUser.Id);
            bool isLiked = false;
            if(userLike != null)
            {
                sourceUser.LikedUsers.Remove(userLike);
            }
            else
            {
                userLike = new UserLike
                {
                    SourceUserId = (int.Parse(sourceUserId)),
                    TargetUserId = likedUser.Id,
                };
                sourceUser.LikedUsers.Add(userLike);
                isLiked = true;
            }
            await _userRepository.SaveAllAsync();
            return isLiked? Ok("Liked") : NoContent();
        }

        [HttpGet] 
        public async Task<ActionResult<IEnumerable<LikeDTO>>> GetUserLikes(string predicate)
        {
            var users = await _likesRepository.GetUserLikes(predicate, int.Parse(User.GetUserId()));

            return Ok(users);
        }
    }
}