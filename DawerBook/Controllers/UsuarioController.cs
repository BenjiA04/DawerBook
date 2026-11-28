using Microsoft.AspNetCore.Authorization;
using DawerBook.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace DawerBook.Controllers
{
    public class UsuariosController : Controller
    {
        private readonly MyDbContext _context;

        public UsuariosController(MyDbContext context)
        {
            _context = context;
        }

        // CONSULTAR Y BUSCAR USUARIOS
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Index(string? buscar)
        {
            // Prepara la consulta
            var usuarios = _context.Usuarios.AsQueryable();

            // Aquí agregaremos el filtro cuando confirmemos
            // las propiedades del modelo Usuarios.

            // Ejecuta la consulta y envía los resultados
            return View(await usuarios.ToListAsync());
        }

        // MOSTRAR FORMULARIO DE REGISTRO
        [HttpGet]
        public async Task<IActionResult> Crear()
        {
            int siguienteId = (await _context.Usuarios.MaxAsync(u => (int?)u.Id) ?? 0) + 1;

            var usuario = new Usuarios
            {
                Carnet = $"A{siguienteId:D3}"
            };

            return View(usuario);
        }

        // REGISTRAR USUARIO
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Crear(Usuarios usuario)
        {
            // Comprueba las validaciones del modelo
            if (!ModelState.IsValid)
            {
                return View(usuario);
            }

            usuario.Nombre = usuario.Nombre.Trim().ToUpper();

            // Buscar si hay un usuario con ese mismo correo
            var confirmarCorreoDuplicado = _context.Usuarios.Any(p => p.Correo == usuario.Correo);

            if (confirmarCorreoDuplicado)
            {
                ModelState.AddModelError("Correo", "Ya existe un usuario con este correo registrado");
                return View(usuario);
            }

            // Carnet temporal
            usuario.Carnet = $"TEMP-{Guid.NewGuid():N}";

            // Agrega el usuario
            _context.Usuarios.Add(usuario);

            // Guarda en la base de datos
            await _context.SaveChangesAsync();

            // Generamos el carnet
            usuario.Carnet = $"A{usuario.Id:D3}";

            // Guarda en la base de datos el carnet
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Usuario creado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // MOSTRAR FORMULARIO DE EDICIÓN
        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            // Busca el usuario por su ID
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        // GUARDAR CAMBIOS DEL USUARIO
        [HttpPost]
        public async Task<IActionResult> Editar(int id, Usuarios datos)
        {
            if (!ModelState.IsValid)
            {
                return View(datos);
            }

            // Busca el usuario original
            var usuarioBuscado = await _context.Usuarios.FindAsync(id);

            if (usuarioBuscado == null)
            {
                return NotFound();
            }

            // En cuyo caso el usuario no modifique el correo y lo deje igual no se cargara este codigo
            if(usuarioBuscado.Correo != datos.Correo)
            {
                // Buscar si hay un usuario con ese mismo correo
                var confirmarCorreoDuplicado = _context.Usuarios.Any(p => p.Correo == datos.Correo);

                if (confirmarCorreoDuplicado)
                {
                    ModelState.AddModelError("Correo", "Ya existe un usuario con este correo registrado");
                    return View(datos);
                }
            }

            // Aquí actualizaremos las propiedades permitidas
            // cuando confirmemos el modelo Usuarios.
            usuarioBuscado.Nombre = datos.Nombre.Trim().ToUpper();
            usuarioBuscado.Correo = datos.Correo;
            usuarioBuscado.Carnet = datos.Carnet;

            // Guarda en la base de datos
            await _context.SaveChangesAsync();

            TempData["Exito"] = "Usuario modificado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // ELIMINAR USUARIO
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Eliminar(int id)
        {
            // Busca el usuario
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            // Comprueba si tiene préstamos registrados
            bool tienePrestamos = await _context.Prestamos
                .AnyAsync(p => p.UsuarioId == id);

            if (tienePrestamos)
            {
                TempData["Error"] = "No se puede eliminar un usuario con historial de préstamos.";

                return RedirectToAction(nameof(Index));
            }

            // Elimina el usuario
            _context.Usuarios.Remove(usuario);

            await _context.SaveChangesAsync();

            TempData["Exito"] = "Usuario eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}
