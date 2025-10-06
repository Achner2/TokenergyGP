namespace TokenergyEpmApi.Services.Abstractions
{
    // 𒄬 Interfaz para proveer valores por defecto y generar PAN de medidor
    public interface IDefaultsProvider
    {




        // 𒄬 Obtiene los valores por defecto para Estandar, SGC, Año Base, TI y llaves Ktc/Krn/Ken
        (string Estandar, string Sgc, string AnoBase, string Ti, int Ktc, int Krn, int Ken) GetDefaults();




        // 𒄬 Construye el PAN de un medidor a partir de su serial
        string BuildMeterPan(string serial);
    }
}
