namespace Equisigner.Core.Utilitarios;

/// <summary>Valores fijos de negocio de Equisigner (valores por defecto, prefijos y rejilla de posiciones de firma).</summary>
public static class ConstantesNegocio
{
    /// <summary>Valores por defecto de una solicitud cuando el solicitante no los informa.</summary>
    public static class SolicitudDefaults
    {
        public const string Celular = "0962996666";
        public const string Email = "equisigner@equisuiza.com";
        public static readonly string[] EmailNotificantesBlockList = ["cabrerab@produbanco.com"];
    }

    /// <summary>Parámetros generales del negocio.</summary>
    public static class Parametros
    {
        public const string Celular = "0962996666";

        /// <summary>Código de la entidad excluida del despacho a los sistemas CRM.</summary>
        public const string CodigoEntidadExcluidaCrm = CodigosCatalogo.Entidades.Finiquito;

        /// <summary>Prefijo de la identificación autogenerada de una solicitud maestra.</summary>
        public const string PrefijoSolicitudMaestra = "SOL-M-";
    }


    /// <summary>Identificadores del catálogo <c>PermisoVisualizacion</c> (sembrado por la migración).</summary>
    public static class PermisosDeVisualizacion
    {
        public const int Normal = 1;
        public const int Administrador = 2;
    }

    /// <summary>
    /// Rejilla fija de 27 posiciones de firma (3 columnas x 9 filas) para ubicar la firma en el documento según el
    /// orden del firmante en una firma masiva. Formato: <c>"x1,y1,x2,y2"</c>.
    /// </summary>
    public static class PosicionesFirma
    {
        private static readonly int[] ColumnasX1 = [10, 200, 400];
        private const int AnchoCelda = 140;
        private const int AltoCelda = 60;
        private const int PasoFila = 90;
        private const int Y1Superior = 750;

        public static readonly IReadOnlyDictionary<int, string> Lista = Enumerable.Range(1, 27).ToDictionary(
            posicion => posicion,
            posicion =>
            {
                var columna = (posicion - 1) % 3;
                var fila = (posicion - 1) / 3;
                var x1 = ColumnasX1[columna];
                var y1 = Y1Superior - PasoFila * fila;
                return $"{x1},{y1},{x1 + AnchoCelda},{y1 + AltoCelda}";
            });
    }
}
