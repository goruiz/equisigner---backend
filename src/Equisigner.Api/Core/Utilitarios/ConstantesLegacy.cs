namespace Equisigner.Core.Utilitarios;

/// <summary>
/// Espejo de los valores parametrizados en <c>Utilitarios/Constantes.cs</c> del sistema legacy
/// Equisigner. Centraliza los identificadores legacy (long) usados para resolver los Guid
/// destino consultando la columna <c>IdLegacy</c> embebida en la tabla principal (ej.
/// <c>EstadoEntidad.IdLegacy</c>), evitando que cada Manejador redeclare estos "numeros magicos"
/// por su cuenta.
///
/// IMPORTANTE: estos valores son identificadores del sistema ORIGEN (legacy, tipo long) y NO
/// deben confundirse con los Guid del sistema destino. Para obtener el Guid destino a partir de
/// un valor legacy, consultar la tabla principal filtrando por IdLegacy (ej.
/// <c>dbContext.Estados.Where(e => e.IdLegacy == ConstantesLegacy.Estados.Rechazado)</c>).
/// </summary>
public static class ConstantesLegacy
{
    /// <summary>Identificadores legacy de <c>Constantes.Estados</c> (tabla <c>dbo.Estado</c>).</summary>
    public static class Estados
    {
        public const long Guardado = 1;
        public const long Rechazado = 5;
        public const long Firmado = 6;
        public const long Cancelado = 2;

        public const long Enviado = 8;
        public const long Fallido = 4;
        public const long Reprocesar = 14;
        public const long ReprocesadoExitoso = 15;
        public const long ReprocesadoFallido = 16;
        public const long ReprocesadoEnviado = 17;
        public const long ReprocesarFinanzas = 18;
        public const long ReprocesarFinanzasExitoso = 19;
    }

    /// <summary>Identificadores legacy de <c>Constantes.Entidad</c> (tabla <c>dbo.Entidad</c>).</summary>
    public static class Entidad
    {
        public const long Fianzas = 3;
        public const long Finiquito = 15;
        public const long Poliza = 19;
        public const long PolizaVida = 14;
        public const long RolPago = 12;
        public const long FormularioEmpleados = 16;
        public const long DocumentosRegulatorios = 40;

        public const long FormularioProveedores = 4;
        public const long FormularioPrestadores = 6;
        public const long FormularioClientes = 1;
        public const long FormularioSalvamentos = 2;
        public const long FormularioGarantes = 5;
        public const long FormularioTarjetaEnrolamiento = 11;
        public const long FormularioProveedoresMdm = 80;
    }

    /// <summary>Identificadores legacy de <c>Constantes.Tipo</c> (tabla <c>dbo.Tipo</c>).</summary>
    public static class Tipo
    {
        public const long Maestra = 1;
        public const long Normal = 2;
    }

    /// <summary>Valores por defecto de <c>Constantes.SolicitudDefaults</c>.</summary>
    public static class SolicitudDefaults
    {
        public const string Celular = "0962996666";
        public const string Email = "equisigner@equisuiza.com";
        public static readonly string[] EmailNotificantesBlockList = ["cabrerab@produbanco.com"];
    }

    /// <summary>Parametros generales de <c>Constantes.Parametros</c>.</summary>
    public static class Parametros
    {
        public const string Celular = "0962996666";

        /// <summary>Entidad excepcionada del despacho a sub-sistemas CRM (ver <c>modeloRedireccion.SolicitarRechazo</c>).</summary>
        public const long IdExcepcion = 15;
        public const string Solicitud = "SOL-M-";
    }

    /// <summary>Ids legacy de <c>Constantes.Menu</c> (menus del portal de administracion de Equisigner).</summary>
    public static class Menu
    {
        public const int SolicitudDetalle = 1;
    }

    /// <summary>Ids legacy de <c>Constantes.PermisosDeVisualizacion</c> (portal de administracion de Equisigner).</summary>
    public static class PermisosDeVisualizacion
    {
        public const int Normal = 1;
        public const int Administrador = 2;
    }

    /// <summary>
    /// Espejo de <c>Constantes.PosicionesFirma.Lista</c>: grid fijo de 27 posiciones (3 columnas x 9
    /// filas) usado por <c>Modelos/SolicitudDetalle.cs::Firmar</c> para ubicar la firma en el
    /// documento segun el <c>Orden</c> del firmante dentro de un proceso de firma masiva.
    /// </summary>
    public static class PosicionesFirma
    {
        public static readonly IReadOnlyDictionary<int, string> Lista = new Dictionary<int, string>
        {
            [1] = "10,750,150,810",
            [2] = "200,750,340,810",
            [3] = "400,750,540,810",
            [4] = "10,660,150,720",
            [5] = "200,660,340,720",
            [6] = "400,660,540,720",
            [7] = "10,570,150,630",
            [8] = "200,570,340,630",
            [9] = "400,570,540,630",
            [10] = "10,480,150,540",
            [11] = "200,480,340,540",
            [12] = "400,480,540,540",
            [13] = "10,390,150,450",
            [14] = "200,390,340,450",
            [15] = "400,390,540,450",
            [16] = "10,300,150,360",
            [17] = "200,300,340,360",
            [18] = "400,300,540,360",
            [19] = "10,210,150,270",
            [20] = "200,210,340,270",
            [21] = "400,210,540,270",
            [22] = "10,120,150,180",
            [23] = "200,120,340,180",
            [24] = "400,120,540,180",
            [25] = "10,30,150,90",
            [26] = "200,30,340,90",
            [27] = "400,30,540,90"
        };
    }
}
