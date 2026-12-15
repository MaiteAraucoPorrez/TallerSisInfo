using System.Text.RegularExpressions;
using Breaku.Application.Auth;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Breaku.Domain.Rules;
using static Breaku.Domain.Rules.ReglasRegistro;

namespace Breaku.Tests;

/// <summary>HU31: registro con correo @ucb.edu.bo, verificación por correo y límite de reenvíos.</summary>
public class ReglasRegistroTests
{
    private static readonly DateTime Ahora = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("Ana", "ana@ucb.edu.bo", "breaku2026", "breaku2026", null)]
    [InlineData("Ana", " ana@UCB.edu.bo ", "breaku2026", "breaku2026", null)]
    [InlineData("", "ana@ucb.edu.bo", "breaku2026", "breaku2026", MensajeFaltaNombre)]
    [InlineData("Ana", "ana@gmail.com", "breaku2026", "breaku2026", MensajeCorreoNoInstitucional)]
    [InlineData("Ana", "ana@ucb.edu.bo.evil.com", "breaku2026", "breaku2026", MensajeCorreoNoInstitucional)]
    [InlineData("Ana", "a@b@ucb.edu.bo", "breaku2026", "breaku2026", MensajeCorreoNoInstitucional)]
    [InlineData("Ana", "ana@ucb.edu.bo", "corta1", "corta1", "La contraseña tiene que tener al menos 8 caracteres.")]
    [InlineData("Ana", "ana@ucb.edu.bo", "breaku2026", "breaku2027", ReglasCuenta.MensajeNoCoinciden)]
    public void El_registro_valida_nombre_correo_y_contrasena(string nombre, string correo, string clave, string confirmacion, string? error)
        => Assert.Equal(error, ValidarRegistro(nombre, correo, clave, confirmacion));

    [Fact]
    public void El_token_es_aleatorio_y_largo_y_no_lleva_caracteres_que_rompan_la_url()
    {
        var a = GenerarToken();
        var b = GenerarToken();

        Assert.NotEqual(a, b);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", a);
    }

    [Fact]
    public void El_hash_es_sha256_en_hexadecimal_y_no_es_el_token()
    {
        var token = GenerarToken();

        var hash = HashDelToken(token);

        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.NotEqual(token, hash);
        Assert.Equal(hash, HashDelToken(token));
        // Valor conocido de SHA-256("abc").
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", HashDelToken("abc"));
    }

    [Fact]
    public void El_enlace_vence_a_las_24_horas()
        => Assert.Equal(Ahora.AddHours(24), Vencimiento(Ahora));

    [Fact]
    public void El_estado_del_enlace_distingue_valido_vencido_y_usado()
    {
        Assert.Equal(EstadoToken.Valido, Estado(Ahora.AddMinutes(1), null, Ahora));
        Assert.Equal(EstadoToken.Vencido, Estado(Ahora, null, Ahora));
        Assert.Equal(EstadoToken.Vencido, Estado(Ahora.AddSeconds(-1), null, Ahora));
        Assert.Equal(EstadoToken.Usado, Estado(Ahora.AddHours(5), Ahora.AddMinutes(-1), Ahora));
        Assert.Equal(EstadoToken.Usado, Estado(Ahora.AddHours(-5), Ahora.AddHours(-6), Ahora));
    }

    // ---------- límite de reenvíos

    [Fact]
    public void Sin_envios_previos_se_puede_enviar()
        => Assert.Null(EsperaParaEnviar([], Ahora));

    [Fact]
    public void Dentro_del_minuto_se_espera_lo_que_falta()
    {
        var espera = EsperaParaEnviar([Ahora.AddSeconds(-20)], Ahora);

        Assert.Equal(TimeSpan.FromSeconds(40), espera);
    }

    [Fact]
    public void Pasado_el_minuto_se_puede_volver_a_enviar()
        => Assert.Null(EsperaParaEnviar([Ahora.AddSeconds(-61)], Ahora));

    [Fact]
    public void Con_cinco_envios_en_la_ultima_hora_hay_que_esperar_a_que_salga_el_mas_viejo()
    {
        var envios = new[] { 55, 40, 30, 20, 10 }.Select(m => Ahora.AddMinutes(-m)).ToList();

        var espera = EsperaParaEnviar(envios, Ahora);

        Assert.Equal(TimeSpan.FromMinutes(5), espera);
    }

    [Fact]
    public void Cuatro_envios_en_la_hora_todavia_permiten_uno_mas()
    {
        var envios = new[] { 50, 40, 30, 20 }.Select(m => Ahora.AddMinutes(-m)).ToList();

        Assert.Null(EsperaParaEnviar(envios, Ahora));
    }

    [Fact]
    public void Los_envios_de_hace_mas_de_una_hora_no_cuentan()
    {
        var envios = new[] { 61, 70, 80, 90, 100, 110 }.Select(m => Ahora.AddMinutes(-m)).ToList();

        Assert.Null(EsperaParaEnviar(envios, Ahora));
    }

    [Fact]
    public void Si_se_cumplen_los_dos_limites_se_espera_el_mayor()
    {
        // 5 en la hora (el más viejo sale en 30 min) y el último hace 10 s (faltan 50 s).
        var envios = new[] { Ahora.AddMinutes(-30), Ahora.AddMinutes(-25), Ahora.AddMinutes(-20), Ahora.AddMinutes(-15), Ahora.AddSeconds(-10) };

        Assert.Equal(TimeSpan.FromMinutes(30), EsperaParaEnviar(envios, Ahora));
    }
}

public class RegistroServiceTests
{
    private static readonly DateTime Inicio = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    private static RegistroRequest Datos(string correo = "ana@ucb.edu.bo", string clave = "breaku2026")
        => new("Ana Pérez", correo, clave, clave);

    private static (RegistroService Servicio, RepoFalso Repo, CorreoFalso Correo, Reloj Reloj) Armar(bool correoFalla = false)
    {
        var repo = new RepoFalso();
        var correo = new CorreoFalso { Falla = correoFalla };
        var reloj = new Reloj(Inicio);
        var servicio = new RegistroService(repo, new HasherFalso(), correo, new OpcionesVerificacion("https://breaku.test/"), reloj);
        return (servicio, repo, correo, reloj);
    }

    private static string TokenDelCorreo(MensajeCorreo m) => Regex.Match(m.Texto, @"token=([A-Za-z0-9_-]+)").Groups[1].Value;

    // ---------- registro

    [Fact]
    public async Task Registrar_crea_la_cuenta_sin_verificar_con_la_contrasena_cifrada_y_manda_el_enlace()
    {
        var (servicio, repo, correo, _) = Armar();

        var respuesta = await servicio.RegistrarAsync(Datos());

        var usuario = Assert.Single(repo.Usuarios);
        Assert.False(usuario.CorreoVerificado);
        Assert.Equal("ESTUDIANTE", usuario.Rol);
        Assert.True(usuario.Activo);
        Assert.Equal("h:breaku2026", usuario.PasswordHash);
        Assert.Equal("ana@ucb.edu.bo", respuesta.Correo);
        Assert.Equal(MensajeRevisaTuCorreo, respuesta.Mensaje);

        var mensaje = Assert.Single(correo.Enviados);
        Assert.Equal("ana@ucb.edu.bo", mensaje.DestinoCorreo);
        Assert.Contains("https://breaku.test/verificar-correo?token=", mensaje.Texto);
        Assert.Contains("https://breaku.test/verificar-correo?token=", mensaje.Html);
    }

    [Fact]
    public async Task Registrar_guarda_solo_el_hash_del_token_y_vence_en_24_horas()
    {
        var (servicio, repo, correo, _) = Armar();

        await servicio.RegistrarAsync(Datos());

        var token = TokenDelCorreo(correo.Enviados.Single());
        var guardado = Assert.Single(repo.Tokens);
        Assert.NotEmpty(token);
        Assert.Equal(HashDelToken(token), guardado.TokenHash);
        Assert.NotEqual(token, guardado.TokenHash);
        Assert.Equal(Inicio.AddHours(24), guardado.ExpiraEn);
        Assert.Null(guardado.UsadoEn);
    }

    [Theory]
    [InlineData("ana@gmail.com", "breaku2026")]
    [InlineData("ana@ucb.edu.bo", "corta1")]
    public async Task Registrar_con_datos_invalidos_no_crea_nada_ni_manda_correo(string correo, string clave)
    {
        var (servicio, repo, enviados, _) = Armar();

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RegistrarAsync(Datos(correo, clave)));

        Assert.Equal("VALIDACION", ex.Codigo);
        Assert.Empty(repo.Usuarios);
        Assert.Empty(enviados.Enviados);
    }

    [Fact]
    public async Task Registrar_con_un_correo_ya_verificado_dice_que_inicie_sesion_y_no_toca_la_cuenta()
    {
        var (servicio, repo, correo, _) = Armar();
        repo.Usuarios.Add(new Usuario { Id = 1, Email = "ana@ucb.edu.bo", Nombre = "Ana", PasswordHash = "h:vieja1234", CorreoVerificado = true, Activo = true, Rol = "ESTUDIANTE" });

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RegistrarAsync(Datos()));

        Assert.Equal("CUENTA_EXISTENTE", ex.Codigo);
        Assert.Equal(MensajeCuentaExistente, ex.Message);
        Assert.Equal("h:vieja1234", repo.Usuarios.Single().PasswordHash);
        Assert.Empty(correo.Enviados);
    }

    [Fact]
    public async Task Una_cuenta_con_baja_no_se_puede_registrar_de_nuevo_y_el_mensaje_no_dice_el_motivo()
    {
        var (servicio, repo, correo, _) = Armar();
        repo.Usuarios.Add(new Usuario { Id = 1, Email = "ana@ucb.edu.bo", Nombre = "Ana", PasswordHash = "h:x", CorreoVerificado = false, Activo = false, Rol = "ESTUDIANTE" });
        repo.Bloqueados.Add(1);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RegistrarAsync(Datos()));

        Assert.Equal("NO_DISPONIBLE", ex.Codigo);
        Assert.Equal(MensajeNoDisponible, ex.Message);
        Assert.Empty(correo.Enviados);
        Assert.Empty(repo.Tokens);
    }

    [Fact]
    public async Task Volver_a_registrar_un_correo_sin_verificar_reemplaza_los_datos_y_deja_vencido_el_enlace_anterior()
    {
        var (servicio, repo, correo, reloj) = Armar();
        await servicio.RegistrarAsync(Datos());
        reloj.Avanzar(TimeSpan.FromMinutes(2));

        await servicio.RegistrarAsync(new RegistroRequest("Ana María", "ana@ucb.edu.bo", "otraclave99", "otraclave99"));

        var usuario = Assert.Single(repo.Usuarios);
        Assert.Equal("Ana María", usuario.Nombre);
        Assert.Equal("h:otraclave99", usuario.PasswordHash);
        Assert.Equal(2, repo.Tokens.Count);
        Assert.True(repo.Tokens[0].ExpiraEn <= reloj.Ahora, "el primer enlace quedó vencido");
        Assert.Equal(2, correo.Enviados.Count);
    }

    [Fact]
    public async Task Volver_a_registrar_dentro_del_minuto_respeta_el_limite()
    {
        var (servicio, repo, correo, _) = Armar();
        await servicio.RegistrarAsync(Datos());

        var ex = await Assert.ThrowsAsync<DemasiadosEnviosException>(() => servicio.RegistrarAsync(Datos()));

        Assert.Equal(TimeSpan.FromMinutes(1), ex.Espera);
        Assert.Single(repo.Tokens);
        Assert.Single(correo.Enviados);
    }

    [Fact]
    public async Task Si_el_correo_no_sale_la_cuenta_queda_creada_y_se_avisa()
    {
        var (servicio, repo, _, _) = Armar(correoFalla: true);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RegistrarAsync(Datos()));

        Assert.Equal("CORREO_NO_ENVIADO", ex.Codigo);
        Assert.Single(repo.Usuarios);
    }

    // ---------- verificación

    [Fact]
    public async Task Un_enlace_valido_verifica_el_correo()
    {
        var (servicio, repo, correo, _) = Armar();
        await servicio.RegistrarAsync(Datos());

        var respuesta = await servicio.VerificarAsync(new VerificarCorreoRequest(TokenDelCorreo(correo.Enviados.Single())));

        Assert.Equal(MensajeCuentaVerificada, respuesta.Mensaje);
        Assert.True(repo.Usuarios.Single().CorreoVerificado);
        Assert.NotNull(repo.Tokens.Single().UsadoEn);
    }

    [Fact]
    public async Task Un_enlace_vencido_no_verifica()
    {
        var (servicio, repo, correo, reloj) = Armar();
        await servicio.RegistrarAsync(Datos());
        reloj.Avanzar(TimeSpan.FromHours(24));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => servicio.VerificarAsync(new VerificarCorreoRequest(TokenDelCorreo(correo.Enviados.Single()))));

        Assert.Equal("ENLACE_INVALIDO", ex.Codigo);
        Assert.Equal(MensajeEnlaceInvalido, ex.Message);
        Assert.False(repo.Usuarios.Single().CorreoVerificado);
    }

    [Fact]
    public async Task Un_enlace_justo_antes_de_vencer_todavia_sirve()
    {
        var (servicio, repo, correo, reloj) = Armar();
        await servicio.RegistrarAsync(Datos());
        reloj.Avanzar(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));

        await servicio.VerificarAsync(new VerificarCorreoRequest(TokenDelCorreo(correo.Enviados.Single())));

        Assert.True(repo.Usuarios.Single().CorreoVerificado);
    }

    [Fact]
    public async Task Un_enlace_ya_usado_no_sirve_una_segunda_vez()
    {
        var (servicio, repo, correo, _) = Armar();
        await servicio.RegistrarAsync(Datos());
        var peticion = new VerificarCorreoRequest(TokenDelCorreo(correo.Enviados.Single()));
        await servicio.VerificarAsync(peticion);
        repo.Usuarios.Single().CorreoVerificado = false; // aunque la cuenta siguiera sin verificar, el enlace ya se gastó

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.VerificarAsync(peticion));

        Assert.Equal("ENLACE_INVALIDO", ex.Codigo);
        Assert.False(repo.Usuarios.Single().CorreoVerificado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("un-token-que-nunca-existio")]
    public async Task Un_enlace_vacio_o_desconocido_da_el_mismo_error(string? token)
    {
        var (servicio, _, _, _) = Armar();

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.VerificarAsync(new VerificarCorreoRequest(token)));

        Assert.Equal("ENLACE_INVALIDO", ex.Codigo);
    }

    [Fact]
    public async Task Una_cuenta_bloqueada_no_se_verifica_con_su_enlace()
    {
        var (servicio, repo, correo, _) = Armar();
        await servicio.RegistrarAsync(Datos());
        repo.Bloqueados.Add(repo.Usuarios.Single().Id);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => servicio.VerificarAsync(new VerificarCorreoRequest(TokenDelCorreo(correo.Enviados.Single()))));

        Assert.Equal("ENLACE_INVALIDO", ex.Codigo);
        Assert.False(repo.Usuarios.Single().CorreoVerificado);
    }

    // ---------- reenvío

    [Fact]
    public async Task Reenviar_manda_un_enlace_nuevo_y_deja_sin_efecto_el_anterior()
    {
        var (servicio, repo, correo, reloj) = Armar();
        await servicio.RegistrarAsync(Datos());
        var viejo = TokenDelCorreo(correo.Enviados.Single());
        reloj.Avanzar(TimeSpan.FromMinutes(2));

        var respuesta = await servicio.ReenviarAsync(new ReenviarVerificacionRequest("ana@ucb.edu.bo"));

        Assert.Equal(MensajeReenvio, respuesta.Mensaje);
        Assert.Equal(2, correo.Enviados.Count);
        var nuevo = TokenDelCorreo(correo.Enviados[1]);
        Assert.NotEqual(viejo, nuevo);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.VerificarAsync(new VerificarCorreoRequest(viejo)));
        await servicio.VerificarAsync(new VerificarCorreoRequest(nuevo));
        Assert.True(repo.Usuarios.Single().CorreoVerificado);
    }

    [Fact]
    public async Task Reenviar_dos_veces_en_el_mismo_minuto_responde_con_la_espera()
    {
        var (servicio, _, correo, reloj) = Armar();
        await servicio.RegistrarAsync(Datos());
        reloj.Avanzar(TimeSpan.FromSeconds(20));

        var ex = await Assert.ThrowsAsync<DemasiadosEnviosException>(
            () => servicio.ReenviarAsync(new ReenviarVerificacionRequest("ana@ucb.edu.bo")));

        Assert.Equal(TimeSpan.FromSeconds(40), ex.Espera);
        Assert.Single(correo.Enviados);
    }

    [Fact]
    public async Task Reenviar_permite_cinco_por_hora_y_el_sexto_espera()
    {
        var (servicio, repo, correo, reloj) = Armar();
        await servicio.RegistrarAsync(Datos()); // el registro cuenta como el primero
        for (var i = 0; i < 4; i++)
        {
            reloj.Avanzar(TimeSpan.FromMinutes(2));
            await servicio.ReenviarAsync(new ReenviarVerificacionRequest("ana@ucb.edu.bo"));
        }
        Assert.Equal(5, correo.Enviados.Count);

        reloj.Avanzar(TimeSpan.FromMinutes(2)); // 10 min desde el primero: el minuto ya pasó, la hora no
        var ex = await Assert.ThrowsAsync<DemasiadosEnviosException>(
            () => servicio.ReenviarAsync(new ReenviarVerificacionRequest("ana@ucb.edu.bo")));

        Assert.Equal(TimeSpan.FromMinutes(50), ex.Espera);
        Assert.Equal(5, repo.Tokens.Count);
        Assert.Equal(5, correo.Enviados.Count);

        reloj.Avanzar(ex.Espera);
        await servicio.ReenviarAsync(new ReenviarVerificacionRequest("ana@ucb.edu.bo"));
        Assert.Equal(6, correo.Enviados.Count);
    }

    [Fact]
    public async Task Reenviar_no_revela_si_la_cuenta_existe_esta_verificada_o_esta_bloqueada()
    {
        var (servicio, repo, correo, _) = Armar();
        repo.Usuarios.Add(new Usuario { Id = 1, Email = "verificada@ucb.edu.bo", Nombre = "V", CorreoVerificado = true, Activo = true, Rol = "ESTUDIANTE" });
        repo.Usuarios.Add(new Usuario { Id = 2, Email = "baja@ucb.edu.bo", Nombre = "B", CorreoVerificado = false, Activo = false, Rol = "ESTUDIANTE" });
        repo.Bloqueados.Add(2);

        foreach (var correoPedido in new[] { "nadie@ucb.edu.bo", "verificada@ucb.edu.bo", "baja@ucb.edu.bo" })
        {
            var respuesta = await servicio.ReenviarAsync(new ReenviarVerificacionRequest(correoPedido));
            Assert.Equal(MensajeReenvio, respuesta.Mensaje);
        }

        Assert.Empty(correo.Enviados);
        Assert.Empty(repo.Tokens);
    }

    [Fact]
    public async Task Reenviar_a_un_correo_que_no_es_institucional_es_un_error_de_validacion()
    {
        var (servicio, _, _, _) = Armar();

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => servicio.ReenviarAsync(new ReenviarVerificacionRequest("ana@gmail.com")));

        Assert.Equal("VALIDACION", ex.Codigo);
    }

    // ---------- falsos

    private sealed class Reloj(DateTime inicio) : TimeProvider
    {
        public DateTime Ahora { get; private set; } = inicio;
        public void Avanzar(TimeSpan t) => Ahora += t;
        public override DateTimeOffset GetUtcNow() => new(Ahora, TimeSpan.Zero);
    }

    private sealed class HasherFalso : IHasherContrasenas
    {
        public string Cifrar(string contrasena) => "h:" + contrasena;
        public bool Verificar(string contrasena, string? hash) => hash is not null && hash == "h:" + contrasena;
    }

    private sealed class CorreoFalso : IEmailSender
    {
        public bool Falla { get; set; }
        public List<MensajeCorreo> Enviados { get; } = [];

        public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken ct = default)
        {
            if (Falla) throw new CorreoNoEnviadoException("falla simulada");
            Enviados.Add(mensaje);
            return Task.CompletedTask;
        }
    }

    private sealed class RepoFalso : IVerificacionCorreoRepository
    {
        private int _siguienteUsuario = 100;
        private long _siguienteToken = 1;

        public List<Usuario> Usuarios { get; } = [];
        public List<Token> Tokens { get; } = [];
        public HashSet<int> Bloqueados { get; } = [];

        public sealed class Token
        {
            public long Id { get; init; }
            public int UsuarioId { get; init; }
            public string TokenHash { get; init; } = "";
            public DateTime ExpiraEn { get; set; }
            public DateTime? UsadoEn { get; set; }
            public DateTime CreadoEn { get; init; }
        }

        public Task<Usuario?> BuscarUsuarioPorCorreoAsync(string correo, CancellationToken ct = default)
            => Task.FromResult(Usuarios.FirstOrDefault(u => string.Equals(u.Email, correo, StringComparison.OrdinalIgnoreCase)));

        public Task<Usuario?> BuscarUsuarioPorIdAsync(int usuarioId, CancellationToken ct = default)
            => Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == usuarioId));

        public Task<ReglasSancion.BloqueoCuenta?> BloqueoAsync(Usuario usuario, DateTime ahoraUtc, CancellationToken ct = default)
            => Task.FromResult(Bloqueados.Contains(usuario.Id) ? new ReglasSancion.BloqueoCuenta("BAJA", "motivo interno", null) : null);

        public Task<Usuario?> CrearUsuarioAsync(Usuario usuario, CancellationToken ct = default)
        {
            usuario.Id = _siguienteUsuario++;
            Usuarios.Add(usuario);
            return Task.FromResult<Usuario?>(usuario);
        }

        public Task ActualizarPendienteAsync(int usuarioId, string nombre, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default)
        {
            var u = Usuarios.Single(x => x.Id == usuarioId);
            u.Nombre = nombre;
            u.PasswordHash = hashContrasena;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<DateTime>>(Tokens.Where(t => t.UsuarioId == usuarioId && t.CreadoEn > desdeUtc).Select(t => t.CreadoEn).ToList());

        public Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default)
        {
            foreach (var t in Tokens.Where(t => t.UsuarioId == usuarioId && t.UsadoEn is null && t.ExpiraEn > ahoraUtc)) t.ExpiraEn = ahoraUtc;
            Tokens.Add(new Token { Id = _siguienteToken++, UsuarioId = usuarioId, TokenHash = tokenHash, ExpiraEn = expiraEn, CreadoEn = ahoraUtc });
            return Task.CompletedTask;
        }

        public Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default)
            => Task.FromResult(Tokens.Where(t => t.TokenHash == tokenHash)
                .Select(t => new TokenVerificacion(t.Id, t.UsuarioId, t.ExpiraEn, t.UsadoEn)).FirstOrDefault());

        public Task<bool> VerificarAsync(long tokenId, int usuarioId, DateTime ahoraUtc, CancellationToken ct = default)
        {
            var token = Tokens.Single(t => t.Id == tokenId);
            if (token.UsadoEn is not null || token.ExpiraEn <= ahoraUtc) return Task.FromResult(false);
            token.UsadoEn = ahoraUtc;
            Usuarios.Single(u => u.Id == usuarioId).CorreoVerificado = true;
            return Task.FromResult(true);
        }
    }
}
