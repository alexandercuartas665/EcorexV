namespace Ecorex.Domain.Enums;

/// <summary>
/// Cuando puede una accion del motor de acciones por filtro (ADR-0056) volver a llegarle al MISMO contacto
/// (ADR-0256). Se persiste como texto. La memoria de "a quien ya se le hizo" es de la ACCION (el paso, todas sus
/// ventanas), no de la ventana: editar las ventanas no la reinicia.
/// </summary>
public enum ContactRepeatMode
{
    /// <summary>Cada dia vuelve a todos (comportamiento historico): el no-repetir dura solo el dia.</summary>
    Daily = 0,

    /// <summary>Una sola vez por contacto (goteo): cada dia sigue con los que faltan hasta cubrir el filtro.</summary>
    Once = 1,

    /// <summary>De nuevo despues de N dias (rotacion): cuando cubre a todos, vuelve a empezar por los mas antiguos.</summary>
    AfterDays = 2
}
