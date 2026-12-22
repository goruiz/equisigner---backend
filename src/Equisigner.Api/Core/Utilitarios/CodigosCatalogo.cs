namespace Equisigner.Core.Utilitarios;

/// <summary>
/// Códigos estables de los catálogos que la lógica de negocio necesita referenciar. Cada catálogo
/// (<c>Estado</c>, <c>Tipo</c>, <c>Entidad</c>) tiene una columna <c>Codigo</c> única; el código nunca
/// cambia aunque cambie su descripción o su <c>Guid</c>. Reemplaza a los "números mágicos" por nombres.
/// </summary>
public static class CodigosCatalogo
{
    /// <summary>Id fijo y reproducible de un registro de catálogo sembrado (catálogo 1 = estados, 2 = tipos).</summary>
    private static Guid Id(int catalogo, int numero) => new($"00000000-0000-0000-{catalogo:0000}-{numero:000000000000}");

    /// <summary>Estados de una solicitud (<c>EstadoEntidad.Codigo</c>).</summary>
    public static class Estados
    {
        public const string Guardado = "GUARDADO";
        public const string Cancelado = "CANCELADO";
        public const string Fallido = "FALLIDO";
        public const string Rechazado = "RECHAZADO";
        public const string Firmado = "FIRMADO";
        public const string Enviado = "ENVIADO";
        public const string Reprocesar = "REPROCESAR";
        public const string ReprocesadoExitoso = "REPROCESADO_EXITOSO";
        public const string ReprocesadoFallido = "REPROCESADO_FALLIDO";
        public const string ReprocesadoEnviado = "REPROCESADO_ENVIADO";
        public const string ReprocesarFinanzas = "REPROCESAR_FINANZAS";
        public const string ReprocesarFinanzasExitoso = "REPROCESAR_FINANZAS_EXITOSO";

        /// <summary>Catálogo completo (id fijo, código y descripción). Lo siembra la migración inicial y el modelo (<c>HasData</c>).</summary>
        public static readonly IReadOnlyList<(Guid Id, string Codigo, string Descripcion)> Todos =
        [
            (Id(1, 1), Guardado, "Guardado"), (Id(1, 2), Cancelado, "Cancelado"), (Id(1, 3), Fallido, "Fallido"),
            (Id(1, 4), Rechazado, "Rechazado"), (Id(1, 5), Firmado, "Firmado"), (Id(1, 6), Enviado, "Enviado"),
            (Id(1, 7), Reprocesar, "Reprocesar"), (Id(1, 8), ReprocesadoExitoso, "Reprocesado exitoso"),
            (Id(1, 9), ReprocesadoFallido, "Reprocesado fallido"), (Id(1, 10), ReprocesadoEnviado, "Reprocesado enviado"),
            (Id(1, 11), ReprocesarFinanzas, "Reprocesar finanzas"), (Id(1, 12), ReprocesarFinanzasExitoso, "Reprocesar finanzas exitoso")
        ];
    }

    /// <summary>Tipos de solicitud (<c>TipoEntidad.Codigo</c>).</summary>
    public static class Tipos
    {
        public const string Maestra = "MAESTRA";
        public const string Normal = "NORMAL";

        public static readonly IReadOnlyList<(Guid Id, string Codigo, string Descripcion)> Todos =
            [(Id(2, 1), Maestra, "Maestra"), (Id(2, 2), Normal, "Normal")];
    }

    /// <summary>Entidades con reglas de negocio propias (<c>EntidadFirmaEntidad.Codigo</c>).</summary>
    public static class Entidades
    {
        public const string Fianzas = "FIANZAS";
        public const string Finiquito = "FINIQUITO";
        public const string Poliza = "POLIZA";
        public const string PolizaVida = "POLIZA_VIDA";
        public const string RolPago = "ROL_PAGO";
        public const string FormularioEmpleados = "FORMULARIO_EMPLEADOS";
        public const string DocumentosRegulatorios = "DOCUMENTOS_REGULATORIOS";
        public const string FormularioProveedores = "FORMULARIO_PROVEEDORES";
        public const string FormularioPrestadores = "FORMULARIO_PRESTADORES";
        public const string FormularioClientes = "FORMULARIO_CLIENTES";
        public const string FormularioSalvamentos = "FORMULARIO_SALVAMENTOS";
        public const string FormularioGarantes = "FORMULARIO_GARANTES";
        public const string FormularioTarjetaEnrolamiento = "FORMULARIO_TARJETA_ENROLAMIENTO";
        public const string FormularioProveedoresMdm = "FORMULARIO_PROVEEDORES_MDM";
    }
}
