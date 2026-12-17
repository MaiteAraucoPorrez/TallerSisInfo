using Breaku.Application.Actividades;
using Breaku.Application.Admin;
using Breaku.Application.Auth;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Comunidades;
using Breaku.Application.Eventos;
using Breaku.Application.Horarios;
using Breaku.Application.Lugares;
using Breaku.Application.Matching;
using Breaku.Application.Notificaciones;
using Breaku.Application.Perfil;
using Breaku.Application.Puentes;
using Breaku.Application.Recomendaciones;
using Breaku.Application.Reportes;
using Breaku.Application.Sanciones;
using Breaku.Application.TiempoReal;
using Breaku.Application.Ubicacion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Breaku.Application;

/// <summary>
/// HU20: los casos de uso de cada módulo se registran acá, igual que <c>AddInfrastructure</c> registra repositorios y
/// servicios externos. Para sumar un módulo: su servicio acá, su repositorio en Infrastructure y su controlador en
/// Presentation; <c>Program.cs</c> no cambia.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Horario, puentes y avisos (HU2, HU3, HU4)
        services.AddScoped<HorarioService>();
        services.AddScoped<FotoHorarioService>();
        services.AddScoped<PuenteService>();
        services.AddScoped<NotificacionService>();

        // Ubicación, perfil y matching (HU5, HU21, HU12)
        services.AddScoped<UbicacionService>();
        services.AddScoped<PerfilService>();
        services.AddScoped<RegistroService>(); // HU31
        services.AddScoped<RestablecimientoService>(); // HU40
        services.AddScoped<MatchingService>();
        services.AddScoped<AfinidadService>();
        services.AddScoped<ConexionService>();
        services.AddScoped<PlanesService>();

        // Lugares y recomendaciones (HU6, HU7)
        services.AddScoped<BusquedaLugaresService>();
        services.AddScoped<IRecuperadorLugares>(sp => sp.GetRequiredService<BusquedaLugaresService>());
        services.AddScoped<RecomendacionService>();
        services.AddScoped(sp => new EnTuPuenteService(
            sp.GetRequiredService<IPuenteRepository>(), sp.GetRequiredService<EventosEnPuenteService>(),
            sp.GetRequiredService<DescubrirComunidadesService>(), TimeProvider.System, sp.GetRequiredService<EventoService>(),
            sp.GetService<IEmparejadorTitulos>()));
        services.AddScoped<FotoLugarService>();

        // Admin y reportes
        services.AddScoped<AdminService>();
        // HU39: alta, edición y desactivación de zonas y categorías del catálogo.
        services.AddScoped<AdminCatalogoService>();
        services.AddScoped(sp => new AdministradoresService(sp.GetRequiredService<IAdministradoresRepository>(),
            sp.GetRequiredService<IHasherContrasenas>(), sp.GetRequiredService<IValidadorSesion>()));
        services.AddScoped<ReporteService>();
        services.AddScoped(sp => new EventoService(
            sp.GetRequiredService<IEventoRepository>(), TimeProvider.System, sp.GetRequiredService<IAvisosAdmin>()));
        services.AddScoped<EventosEnPuenteService>();

        // Actividades y comunidades (HU10, HU11, HU13, HU14, HU15)
        services.AddScoped<ExtraccionActividadService>();
        services.AddScoped<ComunidadService>();
        services.AddScoped<IInvitadorComunidad>(sp => sp.GetRequiredService<ComunidadService>());
        services.AddScoped(sp => new CreacionActividadService(
            sp.GetRequiredService<IActividadRepository>(), TimeProvider.System, sp.GetRequiredService<IInvitadorComunidad>()));
        services.AddScoped<DescubrirComunidadesService>();
        services.AddScoped<AsistenciaService>();
        services.AddScoped<ICierreComunidadesService, CierreComunidadesService>();

        // Eventos del campus: lectura de flyers (HU24)
        services.AddScoped(sp => new ExtraccionEventoService(
            sp.GetRequiredService<ILectorEventoFlyer>(), sp.GetRequiredService<IConvertidorPdf>(),
            sp.GetRequiredService<IExtraccionRepository>(), TimeProvider.System,
            sp.GetRequiredService<ILogger<ExtraccionEventoService>>(), sp.GetRequiredService<IAvisosAdmin>()));

        // Sanciones y baja de usuarios (HU28); la purga la reutiliza HU29
        services.AddScoped(sp => new PurgaUsuarioService(sp.GetRequiredService<IPurgaRepository>(), sp.GetRequiredService<ITransaccion>(),
            sp.GetRequiredService<ITiempoReal>(), TimeProvider.System));
        services.AddScoped(sp => new SancionService(sp.GetRequiredService<ISancionRepository>(), sp.GetRequiredService<PurgaUsuarioService>(),
            sp.GetRequiredService<ITransaccion>(), sp.GetRequiredService<ITiempoReal>(), sp.GetRequiredService<IValidadorSesion>(), TimeProvider.System));
        // Eliminar mi cuenta (HU29): reutiliza la purga de HU28 con eliminarCuenta: true
        services.AddScoped(sp => new EliminarCuentaService(sp.GetRequiredService<IPerfilRepository>(), sp.GetRequiredService<ISancionRepository>(),
            sp.GetRequiredService<PurgaUsuarioService>(), sp.GetRequiredService<ITransaccion>(), sp.GetRequiredService<IHasherContrasenas>(),
            sp.GetRequiredService<IVerificadorGoogle>(), sp.GetRequiredService<IValidadorSesion>(), TimeProvider.System));
        // Un solo validador para todo el proceso: guarda ~60 s lo que lee de la base, con un alcance propio por lectura.
        services.AddSingleton<IValidadorSesion>(sp => new ValidadorSesion(async (usuarioId, ahora, ct) =>
        {
            using var alcance = sp.GetRequiredService<IServiceScopeFactory>().CreateScope();
            return await alcance.ServiceProvider.GetRequiredService<ISancionRepository>().ObtenerEstadoSesionAsync(usuarioId, ahora, ct);
        }, TimeProvider.System));

        // Tiempo real (HU18): a quién avisar. El canal (SignalR) lo registra Presentation.
        services.AddScoped<ITiempoReal, TiempoRealService>();

        // Campanita del admin: reportes nuevos y eventos por revisar.
        services.AddScoped<IAvisosAdmin, AvisosAdminService>();
        services.AddScoped<AlertasAdminService>();
        // HU35: quitar y restaurar comunidades.
        services.AddScoped<Breaku.Application.Admin.ModeracionComunidadesService>();

        return services;
    }
}
