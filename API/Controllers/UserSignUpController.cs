using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using API.Data;
using API.DTO;
using API.Entites;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserSignUpController : ControllerBase
    {
        private readonly DataContext _context;
         public UserSignUpController(DataContext context)
        {
            _context = context;

        }
        [HttpGet]
         public async Task<ActionResult<IEnumerable<SignUpDTO>>> GetSignUpUsers()
        {
            var signUp = await _context.SignUp.ToListAsync();
            var signUpDtos = new List<SignUpDTO>();
            foreach(var user in signUp) {
                var userDto = new SignUpDTO() {
                    UserName = user.UserName,
                    Email = user.Email,

                };
                signUpDtos.Add(userDto);
            }
            return signUpDtos;

        }
         [HttpPost]
        public async Task<ActionResult> PostUser(UserSignUp signUp)
        {
            _context.Add(signUp);
            await _context.SaveChangesAsync();
            return Ok("User Added");

        }
      
    }
}