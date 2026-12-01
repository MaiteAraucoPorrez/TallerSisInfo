namespace Breaku.Application.Common.Interfaces;

/// <summary>
/// Cómo entran las cuentas. <paramref name="EstudiantesConContrasena"/>: false en producción (los estudiantes entran solo
/// con Google); true en desarrollo, porque los estudiantes de prueba no son cuentas reales de Google.
/// </summary>
public sealed record OpcionesCuenta(bool EstudiantesConContrasena = false);
