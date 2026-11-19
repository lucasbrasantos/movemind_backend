using Microsoft.AspNetCore.Identity;

namespace MoveMind.DAO.Entities.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public Usuario? Usuario { get; set; }
        public int VersaoSessao { get; set; }
    }
}
