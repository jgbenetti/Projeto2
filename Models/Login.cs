using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProjetoIntegradorApp.Models
{
    public class Login
    {
        public required string Email { get; set; }
        public required string Senha { get; set; }
    }
}