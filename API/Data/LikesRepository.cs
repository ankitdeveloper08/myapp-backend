

using API.DTO;
using API.Entites;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Data
{
    public class LikesRepository : ILikeRepository
    {
        private readonly DataContext _context;
        public LikesRepository(DataContext context)
        {
            _context = context;
            
        }

        public Task<PagedList<MemberDto>> AssignLikes(PagedList<MemberDto> members, int userId)
        {
            var likedUsers = _context.Likes.ToList();
            for(int i = 0; members.Count > i; i++ )
            {
                foreach(var user in likedUsers)
                {
                    if(user.SourceUserId == userId && members[i].Id == user.TargetUserId)
                    {
                        members[i].IsLiked = true;
                    }
                }
            }
            return Task.FromResult(members);
        }

        public async Task<UserLike> GetUserLike(int SourceUserId, int TargetUserId)
        {
           return await _context.Likes.FindAsync(SourceUserId, TargetUserId);
        }

        public async Task<IEnumerable<LikeDTO>> GetUserLikes(string predicate, int userId)
        {
           var users = _context.Users.OrderBy(u => u.UserName).AsQueryable();
           var likes = _context.Likes.AsQueryable();

           if (predicate == "liked")
           {
            likes = likes.Where(like => like.SourceUserId == userId);
            users = likes.Select(like => like.TargetUser);
           }

            if (predicate == "likedBy")
           {
            likes = likes.Where(like => like.TargetUserId == userId);
            users = likes.Select(like => like.SourceUser);
           }
           return await users.Select(user => new LikeDTO
           {
            UserName = user.UserName,
            knownAs= user.knownAs,
            Age = user.DateOfBirth.CalcuateAge(),
            PhotoUrl = user.Photos.FirstOrDefault(x => x.IsMain).Url,
            City = user.City,
            Id = user.Id
           }).ToListAsync();
        }

        public async Task<AppUser> GetUserWithLikes(int userId)
        {
            return await _context.Users
              .Include(x => x.LikedUsers)
              .FirstOrDefaultAsync(x => x.Id == userId);
        }
    }
}