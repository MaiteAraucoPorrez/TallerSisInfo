using System.Text.Json;

namespace Breaku.Domain;

/// <summary>
/// «Quién hizo qué»: arma la actividad de los administradores con lo que el sistema ya guardaba (historial de cambios de
/// lugares, eventos y cuentas, reportes resueltos y sanciones) y la describe en una frase.
/// </summary>
public static class ReglasActividadAdmin
{
    public const int PorDefecto = 60;
    public const int Maximo = 200;

    public const string TipoLugar = "LUGAR";
    public const string TipoEvento = "EVENTO";
    public const string TipoAdministrador = "ADMINISTRADOR";
    public const string TipoCuenta = "CUENTA";
    public const string TipoCampus = "CAMPUS";
    public const string TipoCategoria = "CATEGORIA";
    public const string TipoReporte = "REPORTE";
    public const string TipoSancion = "SANCION";

    /// <summary>Una fila de <c>historial_cambio</c> hecha por un admin. <c>NombreActual</c>: nombre o título de hoy (null si ya no existe).</summary>
    public sealed record CambioRegistrado(DateTime Fecha, int AdminId, string AdminNombre, string Entidad, int EntidadId, string Accion,
        string? Antes, string? Despues, string? NombreActual);

    public sealed record Movimiento(DateTime Fecha, int AdminId, string AdminNombre, string Tipo, int? ObjetoId, string Descripcion);

    public static int Limite(int? pedido) => pedido is null or < 1 ? PorDefecto : Math.Min(pedido.Value, Maximo);

    public static Movimiento DesdeHistorial(CambioRegistrado c)
    {
        var antes = Leer(c.Antes);
        var despues = Leer(c.Despues);
        var nombre = c.NombreActual ?? Valor(despues, "nombre") ?? Valor(antes, "nombre")
                     ?? Valor(despues, "titulo") ?? Valor(antes, "titulo") ?? $"#{c.EntidadId}";

        return c.Entidad switch
        {
            "LUGAR" => new(c.Fecha, c.AdminId, c.AdminNombre, TipoLugar, c.EntidadId, DescribirLugar(c.Accion, antes, despues, nombre)),
            "EVENTO" => new(c.Fecha, c.AdminId, c.AdminNombre, TipoEvento, c.EntidadId, DescribirEvento(antes, despues, nombre)),
            "USUARIO" => DescribirUsuario(c, antes, despues, nombre),
            "ZONA" => new(c.Fecha, c.AdminId, c.AdminNombre, TipoCampus, c.EntidadId, DescribirCatalogo(c.Accion, antes, despues, "el campus", nombre)),
            "CATEGORIA" => new(c.Fecha, c.AdminId, c.AdminNombre, TipoCategoria, c.EntidadId, DescribirCatalogo(c.Accion, antes, despues, "la categoría", nombre)),
            _ => new(c.Fecha, c.AdminId, c.AdminNombre, c.Entidad, c.EntidadId, $"Cambió {c.Entidad.ToLowerInvariant()} #{c.EntidadId}")
        };
    }

    public static Movimiento DesdeReporte(DateTime fecha, int adminId, string adminNombre, int reporteId, string estado)
        => new(fecha, adminId, adminNombre, TipoReporte, reporteId,
            estado == "DESCARTADO" ? $"Descartó el reporte #{reporteId}" : $"Resolvió el reporte #{reporteId}");

    public static Movimiento DesdeSancion(DateTime fecha, int adminId, string adminNombre, int usuarioId, string usuarioNombre,
        string tipoSancion, bool levantada)
    {
        var que = tipoSancion switch
        {
            "ADVERTENCIA" => "una advertencia",
            "SUSPENSION" => "una suspensión",
            "BAJA" => "la baja",
            _ => "una sanción"
        };
        return new(fecha, adminId, adminNombre, TipoSancion, usuarioId,
            levantada ? $"Levantó {que} de «{usuarioNombre}»" : $"Aplicó {que} a «{usuarioNombre}»");
    }

    /// <summary>Lo más reciente primero, sin pasarse del límite.</summary>
    public static List<Movimiento> Ordenar(IEnumerable<Movimiento> movimientos, int limite)
        => movimientos.OrderByDescending(m => m.Fecha).ThenBy(m => m.Tipo, StringComparer.Ordinal).Take(limite).ToList();

    private static string DescribirLugar(string accion, JsonElement? antes, JsonElement? despues, string nombre)
    {
        if (accion == "CREATE") return $"Creó el lugar «{nombre}»";
        if (accion == "DELETE") return $"Eliminó el lugar «{nombre}»";
        if (Tiene(despues, "estado"))
            return Valor(despues, "estado") == "ACTIVO" ? $"Activó el lugar «{nombre}»" : $"Desactivó el lugar «{nombre}»";
        if (Tiene(despues, "validado"))
            return Valor(despues, "validado") == "true" ? $"Validó el lugar «{nombre}»" : $"Quitó la validación del lugar «{nombre}»";
        if (Tiene(despues, "foto"))
            return Valor(despues, "foto") is null ? $"Quitó la foto del lugar «{nombre}»" : $"Cambió la foto del lugar «{nombre}»";
        return $"Editó el lugar «{nombre}»";
    }

    /// <summary>HU39: zonas y categorías. Solo cuenta como activar o desactivar si <c>activa</c> cambió (editar también la guarda).</summary>
    private static string DescribirCatalogo(string accion, JsonElement? antes, JsonElement? despues, string que, string nombre)
    {
        if (accion == "CREATE") return $"Creó {que} «{nombre}»";
        var estaba = EsVerdadero(Valor(antes, "activa"));
        var queda = EsVerdadero(Valor(despues, "activa"));
        if (Tiene(despues, "activa") && estaba != queda) return $"{(queda ? "Reactivó" : "Desactivó")} {que} «{nombre}»";
        return $"Editó {que} «{nombre}»";
    }

    /// <summary>MySQL guarda el booleano de un parámetro como 1 o 0 dentro del JSON, y como true o false si es un literal.</summary>
    private static bool EsVerdadero(string? valor) => valor is "true" or "1";

    private static string DescribirEvento(JsonElement? antes, JsonElement? despues, string nombre)
    {
        var estadoAntes = Valor(antes, "estado");
        var estadoDespues = Valor(despues, "estado");
        return (estadoAntes, estadoDespues) switch
        {
            ("PENDIENTE", "PUBLICADO") when Valor(antes, "titulo") != Valor(despues, "titulo")
                                         || Valor(antes, "inicio") != Valor(despues, "inicio")
                                         || Valor(antes, "fin") != Valor(despues, "fin") => $"Corrigió y aprobó el evento «{nombre}»",
            ("PENDIENTE", "PUBLICADO") => $"Aprobó el evento «{nombre}»",
            ("PENDIENTE", "RECHAZADO") => $"Rechazó el evento «{nombre}»",
            ("PUBLICADO", "RECHAZADO") => $"Bajó el evento «{nombre}»",
            _ => $"Editó el evento «{nombre}»"
        };
    }

    private static Movimiento DescribirUsuario(CambioRegistrado c, JsonElement? antes, JsonElement? despues, string nombre)
    {
        var propia = c.AdminId == c.EntidadId;
        string descripcion;
        if (c.Accion == "CREATE" && Valor(despues, "rol") == "ADMIN") descripcion = $"Agregó al administrador «{nombre}»";
        else if (Tiene(despues, "activo"))
            descripcion = Valor(despues, "activo") == "true"
                ? $"Reactivó la cuenta de administración de «{nombre}»"
                : $"Desactivó la cuenta de administración de «{nombre}»";
        else if (Tiene(despues, "contrasena"))
            descripcion = propia
                ? "Cambió su contraseña"
                : $"Generó una contraseña temporal para «{nombre}»";
        else descripcion = propia ? "Actualizó los datos de su cuenta" : $"Editó la cuenta de «{nombre}»";

        var tipo = propia ? TipoCuenta : TipoAdministrador;
        return new(c.Fecha, c.AdminId, c.AdminNombre, tipo, c.EntidadId, descripcion);
    }

    private static JsonElement? Leer(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.Clone() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool Tiene(JsonElement? objeto, string clave) => objeto?.TryGetProperty(clave, out _) == true;

    private static string? Valor(JsonElement? objeto, string clave)
    {
        if (objeto is null || !objeto.Value.TryGetProperty(clave, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => v.GetRawText(),
            _ => null
        };
    }
}
