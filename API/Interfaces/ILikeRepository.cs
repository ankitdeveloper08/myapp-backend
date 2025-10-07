

using API.DTO;
using API.Entites;
using API.Helpers;

namespace API.Interfaces
{
    public interface ILikeRepository
    {
      Task<UserLike> GetUserLike(int SourceUserId, int TargetUserId);
      Task<AppUser> GetUserWithLikes(int userId);
      Task<IEnumerable<LikeDTO>> GetUserLikes(string predicate, int userId);
      Task<PagedList<MemberDto>> AssignLikes(PagedList<MemberDto> members, int userId);
    }
}