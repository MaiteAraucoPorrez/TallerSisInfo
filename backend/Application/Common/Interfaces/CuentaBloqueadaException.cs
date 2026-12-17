using Breaku.Domain.Rules;

namespace Breaku.Application.Common.Interfaces;

public sealed class CuentaBloqueadaException : Exception
{
    public ReglasSancion.BloqueoCuenta Bloqueo { get; }

    public CuentaBloqueadaException(ReglasSancion.BloqueoCuenta bloqueo) : base(ReglasSancion.MensajeBloqueo(bloqueo)) => Bloqueo = bloqueo;
}


public sealed class CorreoSinVerificarException : Exception
{
    public CorreoSinVerificarException() : base(Breaku.Domain.Rules.ReglasRegistro.MensajeVerificaParaEntrar) { }
}
