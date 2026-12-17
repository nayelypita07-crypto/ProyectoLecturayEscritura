using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages.Restaurante;

public class MenuModel : PageModel
{
    public ModuloInterfaz Interfaz { get; }

    [TempData]
    public string? MensajeGuardado { get; set; }

    public MenuModel(ModuloInterfaz interfaz)
    {
        Interfaz = interfaz;
    }

    public IActionResult OnGet()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString(LoginModel.RolSessionKey)))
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
        if (string.IsNullOrEmpty(HttpContext.Session.GetString(LoginModel.RolSessionKey)))
            return RedirectToPage("/Login");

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
                    if (archivoPlato.Length > 2_500_000)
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

        var logoDataUrl = ConvertirArchivoADataUrl(logoArchivo);

        Interfaz.ActualizarConfiguracionRestaurante(
            restauranteId,
            capacidadMaxima,
            disponible,
            tiempos,
            precios,
            nuevasImagenes,
            logoDataUrl);

        var nombreRest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId)?.Nombre ?? "el restaurante";
        MensajeGuardado = rechazadasPorTamano > 0
            ? $"Guardado para {nombreRest}, pero {rechazadasPorTamano} foto(s) superaban los 2.5 MB y se omitieron."
            : $"Menú, tiempos e imágenes actualizados para {nombreRest}.";

        return RedirectToPage();
    }

    private static string? ConvertirArchivoADataUrl(IFormFile? archivo)
    {
        if (archivo == null || archivo.Length == 0 || archivo.Length > 2_500_000)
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