namespace Ecorex.Application.Workflows;

/// <summary>
/// Evaluador de las condiciones simples de las aristas de compuertas exclusivas.
/// Formato soportado (y suficiente para esta ola; el RulesEngine llegara en otra):
///   "approval == 'Approved'"   -> verdadero si el resultado de aprobacion es Approved
///   "approval != 'Rejected'"   -> verdadero si el resultado NO es Rejected
///   vacio / null               -> arista por defecto (se toma si ninguna condicion aplica)
/// La comparacion es case-insensitive y admite comillas simples o dobles en el literal.
/// Una expresion con formato desconocido NUNCA aplica (falso, fail-closed).
/// </summary>
public static class WorkflowConditionEvaluator
{
    public const string ApprovalVariable = "approval";

    public static bool IsDefault(string? expression) => string.IsNullOrWhiteSpace(expression);

    /// <summary>
    /// Salida de una compuerta exclusiva para un ApprovalResult: 1) la primera arista cuya condicion
    /// aplica; 2) entre las aristas SIN condicion, la que se LLAMA como el resultado (nombre de la arista
    /// o, si no tiene, del nodo destino; sin distinguir mayusculas); 3) la primera sin condicion.
    /// El paso 2 corrige las compuertas de ramas con nombre y sin condicion (p.ej. "Reparar" /
    /// "No reparable" del flujo de mantenimientos): antes cualquier resultado tomaba la primera rama.
    /// Null si no hay ninguna.
    /// </summary>
    public static T? SelectGatewayEdge<T>(
        IReadOnlyList<T> outgoing, Func<T, string?> condition, Func<T, string?> name, string? approvalResult)
        where T : class
    {
        var match = outgoing.FirstOrDefault(e => Evaluate(condition(e), approvalResult));
        if (match is not null)
        {
            return match;
        }
        var defaults = outgoing.Where(e => IsDefault(condition(e))).ToList();
        var wanted = approvalResult?.Trim();
        if (!string.IsNullOrEmpty(wanted))
        {
            var byName = defaults.FirstOrDefault(e => string.Equals(name(e)?.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
            if (byName is not null)
            {
                return byName;
            }
        }
        return defaults.FirstOrDefault();
    }

    public static bool Evaluate(string? expression, string? approvalResult)
    {
        if (IsDefault(expression))
        {
            // La arista por defecto no "aplica" por condicion: se elige aparte como fallback.
            return false;
        }

        var text = expression!.Trim();
        bool negated;
        int opIndex;
        if ((opIndex = text.IndexOf("==", StringComparison.Ordinal)) >= 0)
        {
            negated = false;
        }
        else if ((opIndex = text.IndexOf("!=", StringComparison.Ordinal)) >= 0)
        {
            negated = true;
        }
        else
        {
            return false;
        }

        var left = text[..opIndex].Trim();
        if (!string.Equals(left, ApprovalVariable, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var right = text[(opIndex + 2)..].Trim();
        if (right.Length >= 2
            && ((right[0] == '\'' && right[^1] == '\'') || (right[0] == '"' && right[^1] == '"')))
        {
            right = right[1..^1];
        }
        else if (right.Length == 0)
        {
            return false;
        }

        var matches = string.Equals(right, approvalResult ?? "", StringComparison.OrdinalIgnoreCase);
        return negated ? !matches : matches;
    }
}
