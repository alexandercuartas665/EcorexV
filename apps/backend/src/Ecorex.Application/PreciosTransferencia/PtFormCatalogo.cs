using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

public enum PtCampoTipo { Texto, Parrafo, Nit, Dv, Correo, Entero, Pesos, Porcentaje, Tasa, Lista, Varias, Tabla, Matriz, Archivo, Calculo }

public sealed record PtColumna(string Clave, string Nombre, PtCampoTipo Tipo);

/// <param name="Destino">Nodo del documento que alimenta.</param>
public sealed record PtSeccion(string Codigo, string Nombre, string? Destino);

public sealed record PtCampo(string Seccion, string Clave, string Nombre, PtCampoTipo Tipo)
{
    /// <summary>Columnas de seis que ocupa en pantalla.</summary>
    public int Ancho { get; init; } = 3;
    public bool Obligatorio { get; init; }
    public string? Ayuda { get; init; }
    public IReadOnlyList<string> Opciones { get; init; } = [];
    public IReadOnlyList<PtColumna> Columnas { get; init; } = [];
    /// <summary>Columna cuyos valores deben sumar 100 %: avisa o impide enviar, segun la opcion del ano (RN-PT-46).</summary>
    public string? Suma100 { get; init; }
    /// <summary>Tabla que pide al menos una fila con todas sus columnas; las filas en blanco no cuentan.</summary>
    public bool FilaCompleta { get; init; }
    /// <summary>Se muestra solo si ese campo, tambien visible, tiene ese valor.</summary>
    public (string Campo, string Valor)? Si { get; init; }
    /// <summary>El cliente puede declarar que el documento no existe.</summary>
    public bool AdmiteBrecha { get; init; }
    /// <summary>Lo trae el sistema del registro: no cuenta como diligenciado por el cliente (RN-PT-40).</summary>
    public bool Previo { get; init; }
}

public sealed record PtFormDef(PtForm Clave, string Titulo, string Descripcion, IReadOnlyList<PtSeccion> Secciones, IReadOnlyList<PtCampo> Campos)
{
    /// <summary>Codigo de la definicion en el constructor de formularios.</summary>
    public string Codigo => $"FORX-{200 + (int)Clave}";
    /// <summary>El requerimiento no define el F5: su contenido lo propone la firma.</summary>
    public bool Propuesta => Clave == PtForm.F5;
    public PtCampo? Campo(string clave) => Campos.FirstOrDefault(c => c.Clave == clave);
}

public sealed record PtRiesgo(string Id, string Familia, string Nombre);

/// <summary>
/// Formularios de captura del cliente (ADR-0269). La clave de cada campo es estable: con ella se guardan las respuestas y
/// se instala en el constructor. Cambiar una clave exige migrar las respuestas.
/// </summary>
public static class PtFormCatalogo
{
    public const string Si = "S\u00ed";
    public const string No = "No";
    public static readonly IReadOnlyList<string> Controles = ["Ninguno", "Parcial", "Fuerte"];

    public static PtFormDef De(PtForm k) => Todos[(int)k - 1];

    /// <summary>Hojas de la plantilla de la matriz de operaciones.</summary>
    public static readonly IReadOnlyList<string> Hojas =
    [
        "Vinculados", "Reporte Operaciones", "Ingresos", "Egresos", "Otros ingresos", "Activos", "Pasivos", "T\u00e9rminos y registro contable", "Garant\u00edas", "Cuadre con EEFF",
    ];

    /// <summary>40 riesgos del F2 en 7 familias (seccion 2.13).</summary>
    public static readonly IReadOnlyList<PtRiesgo> Riesgos =
    [
        new("MER1", "Mercado", "Ca\u00edda de la demanda"),
        new("MER2", "Mercado", "Entrada de nuevos competidores"),
        new("MER3", "Mercado", "Presi\u00f3n de precios"),
        new("MER4", "Mercado", "Dependencia de pocos clientes"),
        new("MER5", "Mercado", "Cambios en las preferencias del consumidor"),
        new("MER6", "Mercado", "Sustituci\u00f3n tecnol\u00f3gica del producto"),
        new("OPE1", "Operativo", "Interrupci\u00f3n de la producci\u00f3n"),
        new("OPE2", "Operativo", "Fallas de calidad"),
        new("OPE3", "Operativo", "Dependencia de proveedores del grupo"),
        new("OPE4", "Operativo", "Capacidad instalada ociosa"),
        new("OPE5", "Operativo", "P\u00e9rdida de personal clave"),
        new("OPE6", "Operativo", "Fallas de los sistemas de informaci\u00f3n"),
        new("FIN1", "Financiero", "Liquidez insuficiente"),
        new("FIN2", "Financiero", "Costo de la financiaci\u00f3n"),
        new("FIN3", "Financiero", "Concentraci\u00f3n de deuda con vinculados"),
        new("FIN4", "Financiero", "Incumplimiento de covenants"),
        new("FIN5", "Financiero", "Variaci\u00f3n de las tasas de inter\u00e9s"),
        new("FIN6", "Financiero", "Deterioro de inversiones"),
        new("CAM1", "Cambiario", "Compras en moneda extranjera"),
        new("CAM2", "Cambiario", "Ventas en moneda extranjera"),
        new("CAM3", "Cambiario", "Deuda en moneda extranjera sin cobertura"),
        new("CAM4", "Cambiario", "Conversi\u00f3n de estados financieros"),
        new("CRE1", "Cr\u00e9dito", "Cartera de clientes vencida"),
        new("CRE2", "Cr\u00e9dito", "Concentraci\u00f3n de la cartera"),
        new("CRE3", "Cr\u00e9dito", "Contraparte vinculada"),
        new("CRE4", "Cr\u00e9dito", "Garant\u00edas insuficientes"),
        new("CRE5", "Cr\u00e9dito", "Anticipos a proveedores"),
        new("REG1", "Regulatorio y tributario", "Cambios en la regulaci\u00f3n sectorial"),
        new("REG2", "Regulatorio y tributario", "Ajustes de precios de transferencia"),
        new("REG3", "Regulatorio y tributario", "Sanciones por documentaci\u00f3n"),
        new("REG4", "Regulatorio y tributario", "Aranceles y comercio exterior"),
        new("REG5", "Regulatorio y tributario", "Retenciones y doble tributaci\u00f3n"),
        new("INV1", "Inventario y producto", "Obsolescencia de inventarios"),
        new("INV2", "Inventario y producto", "P\u00e9rdida o merma"),
        new("INV3", "Inventario y producto", "Garant\u00edas de producto"),
        new("INV4", "Inventario y producto", "Responsabilidad por producto defectuoso"),
        new("INV5", "Inventario y producto", "Retiro del mercado"),
        new("INV6", "Inventario y producto", "Sobreinventario por pron\u00f3stico errado"),
        new("INV7", "Inventario y producto", "Rotura de la cadena log\u00edstica"),
        new("INV8", "Inventario y producto", "Propiedad intelectual del producto"),
    ];

    public static readonly IReadOnlyList<PtFormDef> Todos =
    [
        new(PtForm.F1, "F1 \u00b7 An\u00e1lisis funcional", "Secciones 2.1 a 2.12: identificaci\u00f3n, negocio, funciones, activos, riesgos asumidos y reestructuraciones.",
        [
            new("2.1", "Identificaci\u00f3n de la entidad", "2.2"),
            new("2.2", "Negocio y ventas", "2.2"),
            new("2.4", "Funciones y activos", "2.5"),
            new("2.6", "Riesgos asumidos (resumen)", "2.5"),
            new("2.10", "Reestructuraciones", "2.5"),
            new("2.12", "Operaciones con vinculados (resumen)", null),
        ],
        [
            new("2.1", "razon", "Raz\u00f3n social", PtCampoTipo.Texto) { Obligatorio = true, Previo = true },
            new("2.1", "nit", "NIT (sin DV)", PtCampoTipo.Nit) { Ancho = 2, Obligatorio = true, Previo = true },
            new("2.1", "dv", "DV", PtCampoTipo.Dv) { Ancho = 1, Obligatorio = true, Ayuda = "M\u00f3dulo 11 DIAN (RN-PT-30)", Previo = true },
            new("2.1", "actividad", "Actividad econ\u00f3mica principal", PtCampoTipo.Texto) { Obligatorio = true, Previo = true },
            new("2.1", "contacto", "Correo del responsable", PtCampoTipo.Correo) { Obligatorio = true, Previo = true },
            new("2.1", "certExist", "Certificado de existencia y representaci\u00f3n legal (adjunto)", PtCampoTipo.Archivo) { Ancho = 6, Obligatorio = true, Ayuda = "RN-PT-34: la entidad analizada es la misma del certificado, del RUT y de los estados financieros" },
            new("2.2", "negocio", "Descripci\u00f3n del negocio y evoluci\u00f3n de las ventas", PtCampoTipo.Parrafo) { Ancho = 6, Obligatorio = true },
            new("2.2", "ventasCiudad", "Ventas por ciudad (%)", PtCampoTipo.Tabla) { Ancho = 6, Columnas = [new("ciudad", "Ciudad", PtCampoTipo.Texto), new("pct", "% de las ventas", PtCampoTipo.Porcentaje)], Suma100 = "pct", Ayuda = "Las participaciones deben sumar 100 % (RN-PT-46)" },
            new("2.4", "funciones", "Funciones principales que realiza", PtCampoTipo.Parrafo) { Ancho = 6, Obligatorio = true },
            new("2.4", "activos", "Activos relevantes (tangibles e intangibles)", PtCampoTipo.Parrafo) { Ancho = 6, Obligatorio = true },
            new("2.6", "riesgos", "Riesgos que asume", PtCampoTipo.Varias) { Ancho = 6, Obligatorio = true, Opciones = ["Mercado", "Inventario", "Cr\u00e9dito", "Cambiario", "Producto"], Ayuda = "El detalle, con probabilidad e impacto, se califica en el F2" },
            new("2.10", "reestr", "\u00bfHubo reestructuraciones en el a\u00f1o?", PtCampoTipo.Lista) { Ancho = 2, Obligatorio = true, Opciones = ["No", "S\u00ed"] },
            new("2.10", "reestrDesc", "Describa la reestructuraci\u00f3n", PtCampoTipo.Parrafo) { Ancho = 4, Obligatorio = true, Si = ("reestr", "S\u00ed") },
            new("2.12", "nVinc", "N\u00famero de vinculados con operaciones", PtCampoTipo.Entero) { Obligatorio = true, Ayuda = "V3 lo compara con la matriz (RN-PT-49)" },
            new("2.12", "nOps", "N\u00famero de operaciones", PtCampoTipo.Entero) { Obligatorio = true, Ayuda = "V3 lo compara con la matriz (RN-PT-49)" },
        ]),
        new(PtForm.F2, "F2 \u00b7 Riesgos", "Secci\u00f3n 2.13: 40 riesgos en 7 familias; probabilidad por impacto, riesgo inherente y residual.",
        [
            new("13", "Matriz de calificaci\u00f3n de riesgos", "2.5"),
        ],
        [
            new("13", "matriz", "Responda cada riesgo: si aplica, probabilidad (1-5), impacto (1-5) y control; si no, marque \"No\"", PtCampoTipo.Matriz) { Ancho = 6, Obligatorio = true, Ayuda = "Inherente = probabilidad \u00d7 impacto. Residual = inherente \u00d7 factor del control (Ninguno 1, Parcial 0,6, Fuerte 0,3). Un riesgo sin responder, o marcado \"S\u00ed\" sin probabilidad o impacto, no deja enviar." },
            new("13", "resumen", "Resumen de la calificaci\u00f3n", PtCampoTipo.Calculo) { Ancho = 6 },
        ]),
        new(PtForm.F3, "F3 \u00b7 Competencia y mercado", "Mercado, ciclo de vida, competidores, segmentos y factores que fijan el precio.",
        [
            new("3.1", "Mercado", "2.2"),
            new("3.2", "Competidores", "2.2"),
            new("3.3", "Segmentos", "2.2"),
            new("3.4", "Factores del precio", "2.2"),
        ],
        [
            new("3.1", "mercado", "Descripci\u00f3n del mercado en que compite", PtCampoTipo.Parrafo) { Ancho = 6, Obligatorio = true },
            new("3.1", "ciclo", "Ciclo de vida del producto o servicio", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["Introducci\u00f3n", "Crecimiento", "Madurez", "Declive"] },
            new("3.1", "barreras", "Barreras de entrada", PtCampoTipo.Parrafo),
            new("3.2", "competidores", "Principales competidores", PtCampoTipo.Tabla) { Ancho = 6, Columnas = [new("nombre", "Competidor", PtCampoTipo.Texto), new("pais", "Pa\u00eds", PtCampoTipo.Texto), new("pct", "Participaci\u00f3n %", PtCampoTipo.Porcentaje)] },
            new("3.2", "participacion", "Participaci\u00f3n de mercado propia (%)", PtCampoTipo.Porcentaje) { Ancho = 2, Obligatorio = true },
            new("3.3", "ventasSegmento", "Ventas por segmento (%)", PtCampoTipo.Tabla) { Ancho = 6, Obligatorio = true, Columnas = [new("segmento", "Segmento", PtCampoTipo.Texto), new("pct", "% de las ventas", PtCampoTipo.Porcentaje)], Suma100 = "pct", Ayuda = "Las participaciones deben sumar 100 % (RN-PT-46)" },
            new("3.4", "factoresPrecio", "Qu\u00e9 determina el precio de venta", PtCampoTipo.Varias) { Ancho = 6, Obligatorio = true, Opciones = ["Costo", "Competencia", "Regulaci\u00f3n", "Marca", "Volumen"] },
        ]),
        new(PtForm.F4, "F4 \u00b7 Financiamiento", "10 bloques: pr\u00e9stamos con vinculados, tasas, garant\u00edas, t\u00e9rminos, subcapitalizaci\u00f3n (art. 118-1 ET), intereses y coberturas.",
        [
            new("1", "Bloque 1 \u00b7 Pr\u00e9stamos con vinculados", null),
            new("2", "Bloque 2 \u00b7 Pr\u00e9stamo principal recibido", "3.1"),
            new("3", "Bloque 3 \u00b7 Pr\u00e9stamos otorgados", "3.1"),
            new("4", "Bloque 4 \u00b7 Tasas especiales", null),
            new("5", "Bloque 5 \u00b7 Garant\u00edas", "A"),
            new("6", "Bloque 6 \u00b7 T\u00e9rminos, forma de pago y registro contable", "A"),
            new("7", "Bloque 7 \u00b7 Subcapitalizaci\u00f3n (art. 118-1 ET)", "3.1"),
            new("8", "Bloque 8 \u00b7 Intereses del a\u00f1o", "3.1"),
            new("9", "Bloque 9 \u00b7 Coberturas y derivados", "2.8"),
            new("10", "Bloque 10 \u00b7 Certificaci\u00f3n del revisor fiscal", "A"),
        ],
        [
            new("1", "prestamos", "\u00bfHay pr\u00e9stamos con vinculados?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Ayuda = "Si la respuesta es No, los bloques 2 a 10 no se muestran y el F4 se env\u00eda corto", Previo = true },
            new("2", "prestVinc", "Vinculado prestamista", PtCampoTipo.Texto) { Obligatorio = true, Si = ("prestamos", "S\u00ed") },
            new("2", "principal", "Principal del pr\u00e9stamo", PtCampoTipo.Pesos) { Ancho = 2, Obligatorio = true, Si = ("prestamos", "S\u00ed"), Ayuda = "El tope de sujeci\u00f3n se mide con el principal (RN-PT-12)" },
            new("2", "tasaRef", "Tasa pactada (% E.A.)", PtCampoTipo.Tasa) { Ancho = 2, Obligatorio = true, Si = ("prestamos", "S\u00ed"), Ayuda = "Ej.: 6,8. Valores mayores a 100 o menores a 0,001 se alertan (RN-PT-51)" },
            new("2", "plazo", "Plazo (meses)", PtCampoTipo.Entero) { Ancho = 2, Obligatorio = true, Si = ("prestamos", "S\u00ed") },
            new("3", "otorgados", "\u00bfOtorg\u00f3 pr\u00e9stamos a vinculados?", PtCampoTipo.Lista) { Ancho = 2, Obligatorio = true, Opciones = ["S\u00ed", "No"], Si = ("prestamos", "S\u00ed") },
            new("3", "otorgadosDesc", "Describa los pr\u00e9stamos otorgados", PtCampoTipo.Parrafo) { Ancho = 4, Si = ("otorgados", "S\u00ed") },
            new("4", "tasaEspecial", "\u00bfAlguna tasa es variable o indexada?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Si = ("prestamos", "S\u00ed"), Ayuda = "Por ejemplo, atada a SOFR, IBR o Euribor" },
            new("4", "indice", "\u00cdndice de referencia", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["SOFR", "IBR", "Euribor", "Otro"], Si = ("tasaEspecial", "S\u00ed") },
            new("5", "garantias", "Garant\u00edas otorgadas o recibidas", PtCampoTipo.Tabla) { Ancho = 6, Columnas = [new("tipo", "Tipo de garant\u00eda", PtCampoTipo.Texto), new("otorgante", "Otorgante", PtCampoTipo.Texto), new("monto", "Monto", PtCampoTipo.Pesos)], Si = ("prestamos", "S\u00ed") },
            new("6", "terminos", "T\u00e9rminos, forma de pago y registro contable", PtCampoTipo.Tabla) { Ancho = 6, Columnas = [new("operacion", "Operaci\u00f3n", PtCampoTipo.Texto), new("terminos", "T\u00e9rminos", PtCampoTipo.Texto), new("forma", "Forma de pago", PtCampoTipo.Texto), new("cuenta", "Cuenta contable", PtCampoTipo.Texto)], Si = ("prestamos", "S\u00ed") },
            new("7", "patrimonioLiq", "Patrimonio l\u00edquido del a\u00f1o anterior", PtCampoTipo.Pesos) { Ancho = 2, Obligatorio = true, Si = ("prestamos", "S\u00ed") },
            new("7", "deudaProm", "Deuda promedio con vinculados", PtCampoTipo.Pesos) { Ancho = 2, Obligatorio = true, Si = ("prestamos", "S\u00ed") },
            new("7", "ratio118", "Relaci\u00f3n deuda / patrimonio", PtCampoTipo.Calculo) { Ancho = 2, Si = ("prestamos", "S\u00ed") },
            new("8", "interesesPag", "Intereses pagados a vinculados", PtCampoTipo.Pesos) { Obligatorio = true, Si = ("prestamos", "S\u00ed"), Ayuda = "V2 lo cruza con el tipo 42 de la matriz (RN-PT-48)" },
            new("8", "interesesRec", "Intereses recibidos de vinculados", PtCampoTipo.Pesos) { Si = ("prestamos", "S\u00ed") },
            new("9", "coberturas", "\u00bfHay coberturas o derivados con vinculados?", PtCampoTipo.Lista) { Ancho = 2, Obligatorio = true, Opciones = ["S\u00ed", "No"], Si = ("prestamos", "S\u00ed") },
            new("9", "coberturasDesc", "Describa las coberturas", PtCampoTipo.Parrafo) { Ancho = 4, Si = ("coberturas", "S\u00ed") },
            new("10", "cert118", "Certificaci\u00f3n de la entidad acreedora (art. 118-1)", PtCampoTipo.Archivo) { Ancho = 6, Si = ("prestamos", "S\u00ed"), Ayuda = "El art. 118-1 pide la certificaci\u00f3n de quien presta. Es obligatoria cuando aparece con asterisco" },
        ]),
        new(PtForm.F5, "F5 \u00b7 Intangibles y servicios intragrupo", "Servicios recibidos del grupo (RN-PT-72) e intangibles.",
        [
            new("5.1", "Servicios recibidos del grupo", "3.1"),
            new("5.2", "Intangibles del grupo", "3.1"),
        ],
        [
            new("5.1", "servicios", "\u00bfRecibe servicios de empresas del grupo?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Previo = true },
            new("5.1", "serviciosTabla", "Servicios recibidos", PtCampoTipo.Tabla) { Ancho = 6, FilaCompleta = true, Columnas = [new("servicio", "Servicio", PtCampoTipo.Texto), new("prestador", "Prestador", PtCampoTipo.Texto), new("monto", "Monto del a\u00f1o", PtCampoTipo.Pesos)], Si = ("servicios", "S\u00ed") },
            new("5.1", "pruebaPrestacion", "Prueba de la prestaci\u00f3n (adjunto)", PtCampoTipo.Archivo) { Obligatorio = true, Si = ("servicios", "S\u00ed"), Ayuda = "RN-PT-72: prueba de prestaci\u00f3n, beneficio, no duplicidad y esfuerzo. Sin ella el F5 no se env\u00eda" },
            new("5.1", "beneficio", "Beneficio recibido por la compa\u00f1\u00eda", PtCampoTipo.Parrafo) { Obligatorio = true, Si = ("servicios", "S\u00ed") },
            new("5.1", "noDuplicidad", "\u00bfConfirma que no duplica funciones propias?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Si = ("servicios", "S\u00ed") },
            new("5.1", "bajoValor", "\u00bfSon servicios de bajo valor a\u00f1adido?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Si = ("servicios", "S\u00ed"), Ayuda = "Si lo son, el margen de referencia es del 5 % sin estudio de comparables" },
            new("5.2", "intangibles", "\u00bfUsa intangibles de empresas del grupo?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Previo = true },
            new("5.2", "tipoIntang", "Tipo de intangible", PtCampoTipo.Varias) { Obligatorio = true, Opciones = ["Marca", "Patente", "Know-how", "Software"], Si = ("intangibles", "S\u00ed") },
            new("5.2", "licencia", "Contrato de licencia (adjunto)", PtCampoTipo.Archivo) { Obligatorio = true, Si = ("intangibles", "S\u00ed"), AdmiteBrecha = true },
            new("5.2", "dempe", "An\u00e1lisis DEMPE: qui\u00e9n desarrolla, mejora, mantiene, protege y explota el intangible", PtCampoTipo.Parrafo) { Ancho = 6, Obligatorio = true, Si = ("intangibles", "S\u00ed") },
        ]),
        new(PtForm.F6, "F6 \u00b7 Grupo / maestro", "Estructura del grupo multinacional, informe pa\u00eds por pa\u00eds y pol\u00edticas del grupo. Alimenta el informe maestro.",
        [
            new("6.1", "Grupo multinacional", "2.1"),
            new("6.2", "Informe pa\u00eds por pa\u00eds", "2.1"),
            new("6.3", "Pol\u00edticas del grupo", "2.1"),
        ],
        [
            new("6.1", "grupo", "\u00bfPertenece a un grupo multinacional?", PtCampoTipo.Lista) { Obligatorio = true, Opciones = ["S\u00ed", "No"], Previo = true },
            new("6.1", "matriz", "Matriz controlante", PtCampoTipo.Texto) { Obligatorio = true, Si = ("grupo", "S\u00ed"), Previo = true },
            new("6.1", "paisMatriz", "Pa\u00eds de la matriz", PtCampoTipo.Texto) { Ancho = 2, Obligatorio = true, Si = ("grupo", "S\u00ed") },
            new("6.1", "organigrama", "Organigrama del grupo (adjunto)", PtCampoTipo.Archivo) { Ancho = 4, Obligatorio = true, Si = ("grupo", "S\u00ed"), AdmiteBrecha = true },
            new("6.1", "reestrGrupo", "\u00bfHubo reestructuraciones en el grupo?", PtCampoTipo.Lista) { Ancho = 2, Opciones = ["S\u00ed", "No"], Si = ("grupo", "S\u00ed") },
            new("6.2", "cbc", "Entidad que presenta el informe pa\u00eds por pa\u00eds", PtCampoTipo.Texto) { Obligatorio = true, Si = ("grupo", "S\u00ed"), Ayuda = "Para la notificaci\u00f3n (F120 casillas 37-44; RN-PT-15)" },
            new("6.2", "ingresosConsol", "Ingresos consolidados del grupo (a\u00f1o anterior)", PtCampoTipo.Pesos) { Obligatorio = true, Si = ("grupo", "S\u00ed"), Ayuda = "Umbral del informe pa\u00eds por pa\u00eds: 81.000.000 UVT (RN-PT-15)" },
            new("6.2", "umbral", "Informe pa\u00eds por pa\u00eds", PtCampoTipo.Calculo) { Ancho = 6, Si = ("grupo", "S\u00ed") },
            new("6.3", "politicaPT", "Pol\u00edtica de precios de transferencia del grupo (adjunto)", PtCampoTipo.Archivo) { Si = ("grupo", "S\u00ed"), AdmiteBrecha = true },
            new("6.3", "intangiblesGrupo", "Intangibles relevantes del grupo", PtCampoTipo.Parrafo) { Si = ("grupo", "S\u00ed") },
            new("6.3", "financGrupo", "C\u00f3mo se financia el grupo", PtCampoTipo.Parrafo) { Ancho = 6, Si = ("grupo", "S\u00ed") },
        ]),
        new(PtForm.MAT, "MAT \u00b7 Matriz de operaciones", "Plantilla Excel de 10 hojas; la prioritaria es \"Reporte Operaciones\". Cuadre con los estados financieros (V2) y soportes.",
        [
            new("02", "Hoja 02 \u00b7 Reporte Operaciones (prioritaria)", "3.1"),
            new("00", "Las 10 hojas de la plantilla", null),
            new("05", "Hoja 05 \u00b7 Otros ingresos", "3.1"),
            new("10", "Hoja 10 \u00b7 Cuadre con los estados financieros", "3.1"),
            new("S", "Soportes", "A"),
        ],
        [
            new("02", "matrizXls", "Matriz de operaciones (plantilla Excel)", PtCampoTipo.Archivo) { Ancho = 6, Obligatorio = true, Ayuda = "Se valida al cargar: V1 estructura, reglas del 1125, escala de tasas (RN-PT-47, 50 y 51)" },
            new("00", "hojas", "Hojas le\u00eddas", PtCampoTipo.Calculo) { Ancho = 6 },
            new("05", "otrosIngresos", "Desglose de otros ingresos", PtCampoTipo.Tabla) { Ancho = 6, Columnas = [new("concepto", "Concepto", PtCampoTipo.Texto), new("monto", "Monto", PtCampoTipo.Pesos)], Ayuda = "Separe cada concepto con su monto" },
            new("10", "ingresos", "Ingresos operacionales", PtCampoTipo.Pesos) { Ancho = 2, Obligatorio = true },
            new("10", "costos", "Costos y gastos operacionales", PtCampoTipo.Pesos) { Ancho = 2, Obligatorio = true },
            new("10", "patrimonio", "Patrimonio bruto a 31-dic", PtCampoTipo.Pesos) { Ancho = 2, Obligatorio = true },
            new("10", "egresosVinc", "Egresos con vinculados seg\u00fan los EEFF", PtCampoTipo.Pesos) { Ancho = 6, Obligatorio = true, Ayuda = "Se cruza con la matriz (V2, RN-PT-48)" },
            new("S", "eeff", "Estados financieros firmados (adjunto)", PtCampoTipo.Archivo) { Obligatorio = true },
            new("S", "anexos", "Anexos de los estados financieros (Excel)", PtCampoTipo.Archivo) { Ayuda = "Se revisa al cargar: macros, v\u00ednculos externos, hojas ocultas y nombres de otros clientes (RN-PT-44)" },
            new("S", "contratos", "Contratos intercompa\u00f1\u00eda (adjuntos)", PtCampoTipo.Archivo) { Ancho = 6, Obligatorio = true, AdmiteBrecha = true, Ayuda = "Si no hay contratos escritos puede declararlo como brecha; la firma decide si la admite" },
        ]),
    ];
}
