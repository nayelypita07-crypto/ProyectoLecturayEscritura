using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages.Restaurante;

public class MenuModel : PageModel
{
    private const long MaxBytesImagen = 300_000;

    public ModuloInterfaz Interfaz { get; }

    [TempData]
    public string? MensajeGuardado { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public MenuModel(ModuloInterfaz interfaz)
    {
        Interfaz = interfaz;
    }

    public IActionResult OnGet()
    {
        var rol = HttpContext.Session.GetString(LoginModel.RolSessionKey);
        if (string.IsNullOrEmpty(rol))
            return RedirectToPage("/Login");

        if (rol != "Restaurante" && rol != "Admin")
            return RedirectToPage("/Login");

        return Page();
    }

    public IActionResult OnPostGuardarMenu(
        int restauranteId,
        int capacidadMaxima,
        bool disponible,
        Dictionary<string, int>? tiempos,
        Dictionary<string, decimal>? precios,
        string[]? nombresPlatos,
        IFormFile? logoArchivo)
    {
        var rol = HttpContext.Session.GetString(LoginModel.RolSessionKey);
        if (string.IsNullOrEmpty(rol) || (rol != "Restaurante" && rol != "Admin"))
            return RedirectToPage("/Login");

        if (rol == "Restaurante")
        {
            var restauranteSesionId = HttpContext.Session.GetInt32(LoginModel.RestauranteSessionKey);
            if (!restauranteSesionId.HasValue || restauranteSesionId.Value != restauranteId)
            {
                MensajeError = "No tienes permiso para modificar el menú de otro restaurante.";
                return RedirectToPage();
            }
        }

        var nuevasImagenes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int rechazadasPorTamano = 0;

        if (nombresPlatos != null)
        {
            for (int i = 0; i < nombresPlatos.Length; i++)
            {
                var nombrePlato = nombresPlatos[i];
                if (string.IsNullOrWhiteSpace(nombrePlato)) continue;

                var archivoPlato = Request.Form.Files[$"fotoPlato_{i}"];
                if (archivoPlato != null && archivoPlato.Length > 0)
                {
                    if (archivoPlato.Length > MaxBytesImagen)
                    {
                        rechazadasPorTamano++;
                        continue;
                    }

                    var dataUrl = ConvertirArchivoADataUrl(archivoPlato);
                    if (!string.IsNullOrWhiteSpace(dataUrl))
                        nuevasImagenes[nombrePlato] = dataUrl;
                }
            }
        }

        bool logoExcedioTamano = false;
        string? logoDataUrl = null;
        if (logoArchivo != null && logoArchivo.Length > 0)
        {
            if (logoArchivo.Length > MaxBytesImagen)
                logoExcedioTamano = true;
            else
                logoDataUrl = ConvertirArchivoADataUrl(logoArchivo);
        }

        Interfaz.ActualizarConfiguracionRestaurante(
            restauranteId,
            capacidadMaxima,
            disponible,
            tiempos,
            precios,
            nuevasImagenes,
            logoDataUrl);

        var nombreRest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId)?.Nombre ?? "el restaurante";

        if (logoExcedioTamano || rechazadasPorTamano > 0)
        {
            var avisos = new List<string>();
            if (logoExcedioTamano) avisos.Add("el logo superaba los 300 KB");
            if (rechazadasPorTamano > 0) avisos.Add($"{rechazadasPorTamano} foto(s) de plato superaban los 300 KB");
            MensajeGuardado = $"Guardado para {nombreRest}, pero {string.Join(" y ", avisos)} y se omitieron.";
        }
        else
        {
            MensajeGuardado = $"Menú, tiempos e imágenes actualizados para {nombreRest}.";
        }

        return RedirectToPage();
    }

    private static string? ConvertirArchivoADataUrl(IFormFile? archivo)
    {
        if (archivo == null || archivo.Length == 0 || archivo.Length > MaxBytesImagen)
            return null;

        var contentType = archivo.ContentType.ToLowerInvariant();
        if (contentType is not ("image/jpeg" or "image/png" or "image/webp"))
            return null;

        using var ms = new MemoryStream();
        archivo.CopyTo(ms);
        var base64 = Convert.ToBase64String(ms.ToArray());
        return $"data:{contentType};base64,{base64}";
    }
}