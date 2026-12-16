using System.Text.RegularExpressions;
using Breaku.Application.Auth;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Tests;

/// <summary>HU40: pedir el enlace y restablecer la contraseña.</summary>
public class RestablecimientoServiceTests
{
    private static readonly DateTime Inicio = new(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);
    private const string CorreoAna = "ana@ucb.edu.bo";

    private sealed record Caso(RestablecimientoService Servicio, RepoFalso Repo, CorreoFalso Correo, Reloj Reloj)
    {
        public Task<MensajeResponse> Pedir(string? correo = CorreoAna) => Servicio.PedirEnlaceAsync(new(correo));

        public Task<MensajeResponse> Restablecer(string? token, string? nueva = "nueva2026")
            => Servicio.RestablecerAsync(new(token, nueva));

        public string Token(int envio = 0) => Regex.Match(Correo.Enviados[envio].Texto, @"token=([A-Za-z0-9_-]+)").Groups[1].Value;
    }

    private static Caso Armar(Usuario? usuario = null, bool sinCuenta = false)
    {
        var repo = new RepoFalso
        {
            Usuario = sinCuenta ? null : usuario ?? new Usuario
            {
                Id = 7, Nombre = "Ana", Email = CorreoAna, PasswordHash = "h:vieja2026", Rol = "ESTUDIANTE",
                Activo = true, CorreoVerificado = true
            }
        };
        var correo = new CorreoFalso();
        var reloj = new Reloj(Inicio);
        var servicio = new RestablecimientoService(repo, repo, new HasherFalso(), correo,
            new OpcionesVerificacion("https://breaku.test/"), reloj);
        return new Caso(servicio, repo, correo, reloj);
    }

    private static async Task<string> CodigoDe(Task<MensajeResponse> pedido)
        => (await Assert.ThrowsAsync<ReglaNegocioException>(() => pedido)).Codigo;

    [Fact]
    public async Task El_enlace_apunta_al_frontend_y_solo_se_guarda_el_hash()
    {
        var caso = Armar();

        await caso.Pedir();

        Assert.Contains($"https://breaku.test/restablecer-contrasena?token={caso.Token()}", caso.Correo.Enviados[0].Texto);
        var guardado = Assert.Single(caso.Repo.Tokens);
        Assert.Equal(ReglasRegistro.HashDelToken(caso.Token()), guardado.Hash);
        Assert.Equal(Inicio.AddHours(1), guardado.ExpiraEn);
    }

    [Fact]
    public async Task Con_un_token_valido_guarda_la_contrasena_verifica_el_correo_y_gasta_el_enlace()
    {
        var caso = Armar();
        caso.Repo.Usuario!.CorreoVerificado = false;
        await caso.Pedir();

        await caso.Restablecer(caso.Token());

        Assert.Equal("h:nueva2026", caso.Repo.Usuario.PasswordHash);
        Assert.True(caso.Repo.Usuario.CorreoVerificado);
        Assert.Equal("TOKEN_INVALIDO", await CodigoDe(caso.Restablecer(caso.Token(), "otra2026x")));
        Assert.Equal("h:nueva2026", caso.Repo.Usuario.PasswordHash);
    }

    [Fact]
    public async Task Un_token_vencido_no_sirve()
    {
        var caso = Armar();
        await caso.Pedir();

        caso.Reloj.Avanzar(TimeSpan.FromHours(1));

        Assert.Equal("TOKEN_INVALIDO", await CodigoDe(caso.Restablecer(caso.Token())));
        Assert.Equal("h:vieja2026", caso.Repo.Usuario!.PasswordHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("inventado")]
    public async Task Un_token_que_no_existe_no_sirve(string? token)
        => Assert.Equal("TOKEN_INVALIDO", await CodigoDe(Armar().Restablecer(token)));

    [Fact]
    public async Task Pedir_otro_enlace_invalida_el_anterior()
    {
        var caso = Armar();
        await caso.Pedir();
        caso.Reloj.Avanzar(TimeSpan.FromMinutes(2));
        await caso.Pedir();

        Assert.Equal("TOKEN_INVALIDO", await CodigoDe(caso.Restablecer(caso.Token(0))));
        await caso.Restablecer(caso.Token(1));
    }

    [Theory]
    [InlineData("corta1")]
    [InlineData("sololetras")]
    [InlineData("12345678")]
    [InlineData(null)]
    public async Task Una_contrasena_que_no_cumple_la_regla_no_gasta_el_enlace(string? nueva)
    {
        var caso = Armar();
        await caso.Pedir();

        Assert.Equal("VALIDACION", await CodigoDe(caso.Restablecer(caso.Token(), nueva)));
        await caso.Restablecer(caso.Token());
    }

    [Fact]
    public async Task La_contrasena_no_pasa_de_72_bytes()
    {
        var caso = Armar();
        await caso.Pedir();

        Assert.Equal("VALIDACION", await CodigoDe(caso.Restablecer(caso.Token(), new string('ñ', 36) + "1")));
    }

    [Theory]
    [InlineData("ADMIN", "jefe@gmail.com", "h:vieja2026")]
    [InlineData("ESTUDIANTE", "solo.google@ucb.edu.bo", null)]
    public async Task Admins_con_cualquier_correo_y_cuentas_solo_google_son_elegibles(string rol, string correo, string? hash)
    {
        var caso = Armar(new Usuario { Id = 9, Nombre = "X", Email = correo, Rol = rol, PasswordHash = hash, Activo = true, CorreoVerificado = true });

        await caso.Pedir(correo);
        await caso.Restablecer(caso.Token());

        Assert.Equal("h:nueva2026", caso.Repo.Usuario!.PasswordHash);
    }

    [Theory]
    [InlineData("BAJA")]
    [InlineData("SUSPENSION")]
    [InlineData("DESACTIVADA")]
    public async Task Una_cuenta_bloqueada_no_recibe_correo_y_la_respuesta_es_la_misma(string tipo)
    {
        var caso = Armar();
        caso.Repo.Bloqueo = new ReglasSancion.BloqueoCuenta(tipo, "motivo", null);

        var respuesta = await caso.Pedir();

        Assert.Equal(await Armar().Pedir(), respuesta);
        Assert.Empty(caso.Correo.Enviados);
        Assert.Empty(caso.Repo.Tokens);
    }

    [Fact]
    public async Task Si_la_cuenta_se_bloquea_despues_de_pedirlo_el_enlace_deja_de_servir()
    {
        var caso = Armar();
        await caso.Pedir();
        caso.Repo.Bloqueo = new ReglasSancion.BloqueoCuenta("BAJA", "motivo", null);

        Assert.Equal("TOKEN_INVALIDO", await CodigoDe(caso.Restablecer(caso.Token())));
    }

    [Fact]
    public async Task La_respuesta_es_identica_exista_o_no_la_cuenta_y_aunque_falle_el_correo()
    {
        var conCuenta = Armar();
        var sinCuenta = Armar(sinCuenta: true);
        var falla = Armar();
        falla.Correo.Falla = true;

        var respuesta = await conCuenta.Pedir();

        Assert.Equal(respuesta, await sinCuenta.Pedir());
        Assert.Equal(respuesta, await falla.Pedir());
        Assert.Equal(respuesta, await conCuenta.Pedir("  "));
        Assert.Empty(sinCuenta.Correo.Enviados);
    }

    [Fact]
    public async Task Envia_como_mucho_uno_por_minuto_y_cinco_por_hora_sin_cambiar_la_respuesta()
    {
        var caso = Armar();
        var primera = await caso.Pedir();

        Assert.Equal(primera, await caso.Pedir());
        Assert.Single(caso.Correo.Enviados);

        for (var i = 0; i < 6; i++)
        {
            caso.Reloj.Avanzar(TimeSpan.FromMinutes(2));
            Assert.Equal(primera, await caso.Pedir());
        }
        Assert.Equal(5, caso.Correo.Enviados.Count);

        caso.Reloj.Avanzar(TimeSpan.FromHours(1));
        await caso.Pedir();
        Assert.Equal(6, caso.Correo.Enviados.Count);
    }

    private sealed class Reloj(DateTime inicio) : TimeProvider
    {
        private DateTimeOffset _ahora = new(inicio);
        public override DateTimeOffset GetUtcNow() => _ahora;
        public void Avanzar(TimeSpan cuanto) => _ahora += cuanto;
    }

    private sealed class HasherFalso : IHasherContrasenas
    {
        public string Cifrar(string contrasena) => "h:" + contrasena;
        public bool Verificar(string contrasena, string? hash) => hash == "h:" + contrasena;
    }

    private sealed class CorreoFalso : IEmailSender
    {
        public List<MensajeCorreo> Enviados { get; } = [];
        public bool Falla { get; set; }

        public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken ct = default)
        {
            if (Falla) throw new CorreoNoEnviadoException("caído");
            Enviados.Add(mensaje);
            return Task.CompletedTask;
        }
    }

    private sealed class Enlace
    {
        public required int UsuarioId { get; init; }
        public required string Hash { get; init; }
        public required DateTime ExpiraEn { get; set; }
        public required DateTime CreadoEn { get; init; }
        public DateTime? UsadoEn { get; set; }
    }

    private sealed class RepoFalso : IVerificacionCorreoRepository, IRestablecimientoRepository
    {
        public Usuario? Usuario { get; set; }
        public ReglasSancion.BloqueoCuenta? Bloqueo { get; set; }
        public List<Enlace> Tokens { get; } = [];

        public Task<Usuario?> BuscarUsuarioPorCorreoAsync(string correo, CancellationToken ct = default)
            => Task.FromResult(Usuario is not null && string.Equals(Usuario.Email, correo, StringComparison.OrdinalIgnoreCase) ? Usuario : null);
        public Task<Usuario?> BuscarUsuarioPorIdAsync(int usuarioId, CancellationToken ct = default)
            => Task.FromResult(Usuario?.Id == usuarioId ? Usuario : null);
        public Task<ReglasSancion.BloqueoCuenta?> BloqueoAsync(Usuario usuario, DateTime ahoraUtc, CancellationToken ct = default)
            => Task.FromResult(Bloqueo);

        Task<IReadOnlyList<DateTime>> IRestablecimientoRepository.EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<DateTime>>(Tokens.Where(t => t.UsuarioId == usuarioId && t.CreadoEn > desdeUtc).Select(t => t.CreadoEn).ToList());

        Task IRestablecimientoRepository.GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct)
        {
            foreach (var t in Tokens.Where(t => t.UsuarioId == usuarioId && t.UsadoEn is null && t.ExpiraEn > ahoraUtc)) t.ExpiraEn = ahoraUtc;
            Tokens.Add(new Enlace { UsuarioId = usuarioId, Hash = tokenHash, ExpiraEn = expiraEn, CreadoEn = ahoraUtc });
            return Task.CompletedTask;
        }

        Task<TokenVerificacion?> IRestablecimientoRepository.BuscarTokenAsync(string tokenHash, CancellationToken ct)
        {
            var i = Tokens.FindIndex(t => t.Hash == tokenHash);
            return Task.FromResult(i < 0 ? null : new TokenVerificacion(i, Tokens[i].UsuarioId, Tokens[i].ExpiraEn, Tokens[i].UsadoEn));
        }

        public Task<bool> RestablecerAsync(long tokenId, int usuarioId, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default)
        {
            var t = Tokens[(int)tokenId];
            if (t.UsadoEn is not null || t.ExpiraEn <= ahoraUtc) return Task.FromResult(false);
            t.UsadoEn = ahoraUtc;
            Usuario!.PasswordHash = hashContrasena;
            Usuario.CorreoVerificado = true;
            return Task.FromResult(true);
        }

        // Lo de HU31 que este servicio no usa.
        public Task<Usuario?> CrearUsuarioAsync(Usuario usuario, CancellationToken ct = default) => throw new NotSupportedException();
        public Task ActualizarPendienteAsync(int usuarioId, string nombre, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default) => throw new NotSupportedException();
        Task<IReadOnlyList<DateTime>> IVerificacionCorreoRepository.EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct) => throw new NotSupportedException();
        Task IVerificacionCorreoRepository.GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct) => throw new NotSupportedException();
        Task<TokenVerificacion?> IVerificacionCorreoRepository.BuscarTokenAsync(string tokenHash, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> VerificarAsync(long tokenId, int usuarioId, DateTime ahoraUtc, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
