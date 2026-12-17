using Breaku.Application;
using Breaku.Application.Auth;
using Breaku.Application.Common.Interfaces;
using Breaku.Infrastructure.Persistence;
using Breaku.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using MySqlConnector;
using Breaku.Application.Eventos;
using Breaku.Application.Horarios;
using Breaku.Application.Puentes;
using Breaku.Application.Notificaciones;
using Breaku.Application.Lugares;
using Breaku.Application.Ubicacion;
using Breaku.Application.Recomendaciones;
using Breaku.Application.Perfil;
using Breaku.Application.Admin;
using Breaku.Application.Matching;
using Breaku.Application.Comunidades;
using Breaku.Application.Reportes;
using Breaku.Application.Sanciones;
using Breaku.Application.Actividades;
namespace Breaku.Infrastructure;
public static class DependencyInjection
{
    private static readonly ServerVersion MySqlVersion = new MySqlServerVersion(new Version(8, 0, 46));

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = new MySqlConnectionStringBuilder
        {
            Server = Required(configuration, "DB_HOST"),
            Port = ParsePort(Required(configuration, "DB_PORT")),
            Database = Required(configuration, "DB_NAME"),
            UserID = Required(configuration, "DB_USER"),
            Password = Required(configuration, "DB_PASSWORD"),
            CharacterSet = "utf8mb4",
            SslMode = ParseSslMode(configuration["DB_SSL_MODE"]),
            DateTimeKind = MySqlDateTimeKind.Utc
        }.ConnectionString;

        services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, MySqlVersion));

        services.AddScoped<IDatabaseHealthCheck, DatabaseHealthCheck>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<IHasherContrasenas, HasherBCrypt>();
        // Sin GOOGLE_CLIENT_ID, el inicio con Google queda apagado (el endpoint responde 503 y el botón no aparece).
        services.AddSingleton<IVerificadorGoogle>(sp => new VerificadorGoogle(
            configuration["GOOGLE_CLIENT_ID"], sp.GetRequiredService<ILogger<VerificadorGoogle>>()));

        // HU31: correos de verificación por la API HTTP de Brevo. Las tres claves son obligatorias (sin valor por defecto).
        services.AddSingleton(new OpcionesBrevo(
            Required(configuration, "BREVO_API_KEY"), Required(configuration, "EMAIL_FROM"), Required(configuration, "EMAIL_FROM_NAME")));
        services.AddHttpClient<IEmailSender, BrevoEmailSender>(http =>
        {
            http.BaseAddress = BrevoEmailSender.UrlBase;
            http.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<IVerificacionCorreoRepository, VerificacionCorreoRepository>();
        services.AddScoped<IRestablecimientoRepository, RestablecimientoRepository>(); // HU40

        services.AddScoped<IHorarioRepository, HorarioRepository>();
        services.AddScoped<IPuenteRepository, PuenteRepository>();
        services.AddScoped<INotificacionRepository, NotificacionRepository>();
        services.AddScoped<IAvisosAdminRepository, AvisosAdminRepository>();
        services.AddScoped<IRecomendacionRepository, RecomendacionRepository>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        // HU39: el catálogo de zonas y categorías que gestiona el admin.
        services.AddScoped<IAdminCatalogoRepository, AdminCatalogoRepository>();
        services.AddScoped<IAdministradoresRepository, AdministradoresRepository>();
        services.AddScoped<IEtiquetaRepository, EtiquetaRepository>();

        services.AddScoped<ILugarRepository, LugarRepository>();
        services.AddScoped<IFotoLugarRepository, FotoLugarRepository>();
        AddAsistenteIa(services, configuration);

        services.AddHostedService<AvisoPuentesWorker>();
        services.AddHostedService<CierreComunidadesWorker>();
        services.AddScoped<IUbicacionRepository, UbicacionRepository>();
        services.AddScoped<IPerfilRepository, PerfilRepository>();
        services.AddScoped<IMatchingRepository, MatchingRepository>();
        services.AddScoped<IAfinidadRepository, AfinidadRepository>();
        services.AddScoped<IConexionRepository, ConexionRepository>();
        services.AddScoped<IPlanesRepository, PlanesRepository>();
        services.AddScoped<IExtraccionRepository, ExtraccionRepository>();
        services.AddScoped<IReporteRepository, ReporteRepository>();
        services.AddScoped<IComunidadRepository, ComunidadRepository>();
        services.AddScoped<Breaku.Application.Admin.IModeracionComunidadRepository, ModeracionComunidadRepository>();
        services.AddScoped<IDescubrirComunidadesRepository, DescubrirComunidadesRepository>();
        services.AddScoped<IAsistenciaRepository, AsistenciaRepository>();
        services.AddScoped<IActividadRepository, ActividadRepository>();
        services.AddScoped<ISancionRepository, SancionRepository>();
        services.AddScoped<IPurgaRepository, PurgaRepository>();
        services.AddScoped<IEventoRepository, EventoRepository>();
        services.AddScoped<ITransaccion, TransaccionEf>();
        services.AddSingleton<IConvertidorPdf, ConvertidorPdf>();

        return services;
    }

    private static void AddAsistenteIa(IServiceCollection services, IConfiguration configuration)
    {
        var apiKey = configuration["LLM_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            services.AddScoped<IAsistenteIa, AsistenteIaSimulado>();
            services.AddScoped<IEmparejadorTitulos, EmparejadorTitulosSimulado>();
            services.AddScoped<ILectorHorarioFoto, LectorHorarioNoDisponible>();
            services.AddScoped<ILectorEventoFlyer, LectorEventoNoDisponible>();
            services.AddScoped<IExtractorActividad, ExtractorActividadSimulado>();
            return;
        }

        var urlBase = Required(configuration, "LLM_BASE_URL");
        if (!Uri.TryCreate(urlBase.TrimEnd('/') + "/", UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException("La configuración 'LLM_BASE_URL' debe ser una URL absoluta (ejemplo para Ollama: http://localhost:11434/v1/).");
        }

        var modelo = Required(configuration, "LLM_MODEL");
        var segundos = AsistenteLlm.SegundosMaximosPorDefecto;
        var timeout = configuration["LLM_TIMEOUT_SECONDS"];
        if (!string.IsNullOrWhiteSpace(timeout) && (!int.TryParse(timeout, out segundos) || segundos is < 1 or > 600))
        {
            throw new InvalidOperationException("La configuración 'LLM_TIMEOUT_SECONDS' debe ser un número de segundos entre 1 y 600.");
        }

        services.AddHttpClient(AsistenteLlm.NombreCliente, http =>
        {
            http.BaseAddress = uri;
            http.Timeout = TimeSpan.FromSeconds(segundos);
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        });
        services.AddScoped<IAsistenteIa>(sp => new AsistenteLlm(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(AsistenteLlm.NombreCliente),
            modelo,
            sp.GetRequiredService<ILogger<AsistenteLlm>>()));

        services.AddScoped<IEmparejadorTitulos>(sp => new EmparejadorTitulosLlm(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(AsistenteLlm.NombreCliente),
            modelo,
            sp.GetRequiredService<ILogger<EmparejadorTitulosLlm>>()));

        services.AddScoped<IExtractorActividad>(sp => new ExtractorActividadLlm(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(AsistenteLlm.NombreCliente),
            modelo,
            sp.GetRequiredService<ILogger<ExtractorActividadLlm>>()));

        var modeloImagen = configuration["LLM_MODEL_IMAGEN"];
        if (string.IsNullOrWhiteSpace(modeloImagen)) modeloImagen = modelo;
        services.AddHttpClient(LectorHorarioLlm.NombreCliente, http =>
        {
            http.BaseAddress = uri;
            http.Timeout = TimeSpan.FromSeconds(Math.Max(segundos, LectorHorarioLlm.SegundosMinimos));
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        });
        services.AddScoped<ILectorHorarioFoto>(sp => new LectorHorarioLlm(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(LectorHorarioLlm.NombreCliente),
            modeloImagen,
            sp.GetRequiredService<ILogger<LectorHorarioLlm>>()));
        services.AddScoped<ILectorEventoFlyer>(sp => new LectorEventoLlm(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient(LectorHorarioLlm.NombreCliente),
            modeloImagen,
            sp.GetRequiredService<ILogger<LectorEventoLlm>>()));
    }

    private static string Required(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Falta la configuración '{key}'. Defínela en backend/.env (ver backend/.env.example).");
        }

        return value;
    }

    private static uint ParsePort(string value)
    {
        if (!uint.TryParse(value, out var port) || port is 0 or > 65535)
        {
            throw new InvalidOperationException("La configuración 'DB_PORT' debe ser un puerto válido (1-65535).");
        }

        return port;
    }

    private static MySqlSslMode ParseSslMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return MySqlSslMode.Preferred;
        if (Enum.TryParse<MySqlSslMode>(value, true, out var mode)) return mode;
        throw new InvalidOperationException(
            "La configuración 'DB_SSL_MODE' debe ser Disabled, Preferred, Required, VerifyCA o VerifyFull.");
    }
}