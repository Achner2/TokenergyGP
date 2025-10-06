using System.Globalization;
using System.Text;

namespace TokenergyEpmApi.Utils
{
    public class STS6
    {
        public const string sCodProducto = "02";
        public const string sAplicacion = "TokEnergy_gp_service";
        public bool bEnabledLogs;
        private static byte bVerSts = 6;
        private readonly ILogger<STS6> _logger;



        public STS6(ILogger<STS6> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public byte TKE_Clase(string sClase, string sSubClase, string sReg, string sSerial, string sTI, string sEA, string sTCT, string sTransferAmount, string sTid, out string sMeterPan, out string sMensajeOut, out string sError)
        {
            byte bResp;
            byte bSubClase = Convert.ToByte(sSubClase);
            string sMensaje = "";
            string sMeterPanVerSts = "";
            bResp = 13;
            sMeterPan = "";
            sMensajeOut = "";
            sError = "OK";

            sMeterPan = MeterPan(sSerial, out sError);
            sMeterPanVerSts = MeterPanVerSts(sSerial, out sError);

            _logger.LogInformation("STS6 TKE bClase:{bClase}, bSubClase:{bSubClase}, Serial:{Serial} (MeterPAN:{MeterPan}), TI:{TI}, EA:{EA}, TCT:{TCT}, TransferAmount:{TransferAmount}, sTID:{sTid}",
                sClase, sSubClase, sSerial, sMeterPan, sTI, sEA, sTCT, sTransferAmount, sTid);

            if (sError.StartsWith("OK", StringComparison.OrdinalIgnoreCase))
            {
                int iReg = Convert.ToInt32(sReg);
                if (iReg == 0)
                {
                    sError = "ERROR: Registro Incorrecto";
                    bResp = 1;
                }
                else
                {
                    if (sError.StartsWith("OK", StringComparison.OrdinalIgnoreCase))
                    {
                        sMensaje = "VC";
                        switch (sClase)
                        {
                            case "0":
                                sMensaje = "VC";
                                break;
                            case "2":
                            case "2a":
                            case "2A":
                                sMensaje = "VM";
                                break;
                            default:
                                sMensaje = "VC";
                                break;
                        }
                        sMensaje += Numeric(iReg.ToString());
                        sMensaje += sMeterPanVerSts;
                        sMensaje += Numeric(sTI);
                        sMensaje += Numeric(sEA);
                        sMensaje += Numeric(sTCT);
                        sMensaje += Numeric(sSubClase);
                        string sValor = MantisaFloat(sTransferAmount, Multiplier(0, bSubClase), out sError);
                        if (sError.StartsWith("OK", StringComparison.OrdinalIgnoreCase))
                        {
                            sMensaje += sValor;
                            sMensaje += NumHex(sTid, 6);
                            bResp = 0;
                            sMensajeOut = CreaBloqueSTS(sMensaje);
                            _logger.LogInformation("{sMensajeOut}", sMensajeOut);
                        }
                        else
                        {
                            sError = "ERROR: Valor Incorrecto";
                            bResp = 3;
                        }
                    }
                }
            }
            else
            {
                sError = "ERROR: LUHN Digito verificador incorrecto";
                bResp = 2;
            }
            return bResp;
        }

        public byte TKE_Clase0(string sSubClase, string sReg, string sSerial, string sTI, string sEA, string sTCT, string sTransferAmount, string sTid, out string sMeterPan, out string sMensajeOut, out string sError)
        {
            sError = "ERROR";
            sMensajeOut = "";
            sMeterPan = "";
            byte bResp = TKE_Clase("0", sSubClase, sReg, sSerial, sTI, sEA, sTCT, sTransferAmount, sTid, out sMeterPan, out sMensajeOut, out sError);
            return bResp;
        }

        public byte TKE_Clase2a(string sSubClase, string sReg, string sSerial, string sTI, string sEA, string sTCT, string sTransferAmount, string sTid, out string sMeterPan, out string sMensajeOut, out string sError)
        {
            sError = "ERROR";
            sMensajeOut = "";
            sMeterPan = "";
            byte bResp = TKE_Clase("2", sSubClase, sReg, sSerial, sTI, sEA, sTCT, sTransferAmount, sTid, out sMeterPan, out sMensajeOut, out sError);
            return bResp;
        }

        private int CRC16 = 0xA001;
        public const string sFS = "~";
        public int iSoportaTidRO = 1;
        public static bool TickIncrementado = false;
        private int[] sicrc16tab = {
        0x0000,0x1021,0x2042,0x3063,0x4084,0x50a5,0x60c6,0x70e7,
        0x8108,0x9129,0xa14a,0xb16b,0xc18c,0xd1ad,0xe1ce,0xf1ef,
        0x1231,0x0210,0x3273,0x2252,0x52b5,0x4294,0x72f7,0x62d6,
        0x9339,0x8318,0xb37b,0xa35a,0xd3bd,0xc39c,0xf3ff,0xe3de,
        0x2462,0x3443,0x0420,0x1401,0x64e6,0x74c7,0x44a4,0x5485,
        0xa56a,0xb54b,0x8528,0x9509,0xe5ee,0xf5cf,0xc5ac,0xd58d,
        0x3653,0x2672,0x1611,0x0630,0x76d7,0x66f6,0x5695,0x46b4,
        0xb75b,0xa77a,0x9719,0x8738,0xf7df,0xe7fe,0xd79d,0xc7bc,
        0x48c4,0x58e5,0x6886,0x78a7,0x0840,0x1861,0x2802,0x3823,
        0xc9cc,0xd9ed,0xe98e,0xf9af,0x8948,0x9969,0xa90a,0xb92b,
        0x5af5,0x4ad4,0x7ab7,0x6a96,0x1a71,0x0a50,0x3a33,0x2a12,
        0xdbfd,0xcbdc,0xfbbf,0xeb9e,0x9b79,0x8b58,0xbb3b,0xab1a,
        0x6ca6,0x7c87,0x4ce4,0x5cc5,0x2c22,0x3c03,0x0c60,0x1c41,
        0xedae,0xfd8f,0xcdec,0xddcd,0xad2a,0xbd0b,0x8d68,0x9d49,
        0x7e97,0x6eb6,0x5ed5,0x4ef4,0x3e13,0x2e32,0x1e51,0x0e70,
        0xff9f,0xefbe,0xdfdd,0xcffc,0xbf1b,0xaf3a,0x9f59,0x8f78,
        0x9188,0x81a9,0xb1ca,0xa1eb,0xd10c,0xc12d,0xf14e,0xe16f,
        0x1080,0x00a1,0x30c2,0x20e3,0x5004,0x4025,0x7046,0x6067,
        0x83b9,0x9398,0xa3fb,0xb3da,0xc33d,0xd31c,0xe37f,0xf35e,
        0x02b1,0x1290,0x22f3,0x32d2,0x4235,0x5214,0x6277,0x7256,
        0xb5ea,0xa5cb,0x95a8,0x8589,0xf56e,0xe54f,0xd52c,0xc50d,
        0x34e2,0x24c3,0x14a0,0x0481,0x7466,0x6447,0x5424,0x4405,
        0xa7db,0xb7fa,0x8799,0x97b8,0xe75f,0xf77e,0xc71d,0xd73c,
        0x26d3,0x36f2,0x0691,0x16b0,0x6657,0x7676,0x4615,0x5634,
        0xd94c,0xc96d,0xf90e,0xe92f,0x99c8,0x89e9,0xb98a,0xa9ab,
        0x5844,0x4865,0x7806,0x6827,0x18c0,0x08e1,0x3882,0x28a3,
        0xcb7d,0xdb5c,0xeb3f,0xfb1e,0x8bf9,0x9bd8,0xabbb,0xbb9a,
        0x4a75,0x5a54,0x6a37,0x7a16,0x0af1,0x1ad0,0x2ab3,0x3a92,
        0xfd2e,0xed0f,0xdd6c,0xcd4d,0xbdaa,0xad8b,0x9de8,0x8dc9,
        0x7c26,0x6c07,0x5c64,0x4c45,0x3ca2,0x2c83,0x1ce0,0x0cc1,
        0xef1f,0xff3e,0xcf5d,0xdf7c,0xaf9b,0xbfba,0x8fd9,0x9ff8,
        0x6e17,0x7e36,0x4e55,0x5e74,0x2e93,0x3eb2,0x0ed1,0x1ef0
    };

        public string AjustaPinDec(string sPIN)
        {
            string sResp = "";
            if (string.IsNullOrEmpty(sPIN))
                sResp = "";
            else
            {
                if (sPIN.Length >= 20)
                {
                    if ((sPIN.Substring(0, 20).Equals("00000000000000000000")) || (sPIN.Substring(0, 20).Equals(" ")) || string.IsNullOrEmpty(sPIN))
                        sResp = "";
                    else
                        sResp = sPIN;
                }
            }
            return sResp;
        }

        public int crc16_ccitt(byte[] sbData, int iLen)
        {
            int iPosCrc16;
            int iCrc = 0;
            for (int iCont = 0; iCont < iLen; iCont++)
            {
                iPosCrc16 = ((iCrc >> 8) ^ (int)sbData[iCont]) & 0x00FF;
                iCrc = (iCrc << 8) ^ sicrc16tab[iPosCrc16];
            }
            return iCrc;
        }

        public int crc16(string sbData, int iLen)
        {
            int iCrc = 0;
            for (int iPos = 0; iPos < iLen; iPos++)
            {
                iCrc ^= (int)sbData[iPos];
                for (int iCont = 8; iCont != 0; iCont--)
                {
                    if ((iCrc & 0x0001) != 0)
                    {
                        iCrc >>= 1;
                        iCrc ^= CRC16;
                    }
                    else
                        iCrc >>= 1;
                }
            }
            return iCrc;
        }

        public string AgregaFS(string sCadena)
        {
            return sCadena + sFS;
        }

        private byte LUHN(string sMeterPan, int iLargo)
        {
            byte[] bNumero;
            byte bResp = 0;
            byte bCalcTemp;
            byte bMultiplicador;
            int x;
            bResp = 0;
            if (iLargo == 0)
                iLargo = sMeterPan.Length;
            bNumero = UTF8Encoding.UTF8.GetBytes(sMeterPan);
            iLargo--;
            for (x = 0; x < iLargo - 1; x++)
            {
                if ((bNumero[x] > 0x39) || (bNumero[x] < 0x30))
                    return bResp;
            }
            if (iLargo > 1)
            {
                bMultiplicador = 2;
                for (x = iLargo - 1; x >= 0; x--)
                {
                    bCalcTemp = (byte)((int)(bNumero[x]) - 0x30);
                    bCalcTemp = (byte)((int)(bCalcTemp) * (int)(bMultiplicador));
                    if (bCalcTemp > 9) bCalcTemp -= 9;
                    bResp += bCalcTemp;
                    if (bMultiplicador == 2)
                        bMultiplicador = 1;
                    else
                        bMultiplicador = 2;
                    if (bResp > 10)
                        bResp -= 10;
                }
                if (bResp == 0)
                    bResp = 10;
                bResp = (byte)(0x3A - bResp);
            }
            return bResp;
        }

        private bool LuhnValid(string sMeterPan)
        {
            bool boolResp = false;
            int iLen = sMeterPan.Length;
            byte bLuhn = LUHN(sMeterPan, iLen);
            byte bLuhnMeter = (byte)sMeterPan[iLen - 1];
            if (bLuhnMeter == bLuhn)
                boolResp = true;
            return boolResp;
        }

        public string MeterPan(string sSerial, out string sError)
        {
            string sMeterPan = "";
            string sMeterPanResp = "";
            sError = "OK";
            sSerial = sSerial.Replace(" ", "");
            if ((sSerial.Length == 11) || (sSerial.Length == 13))
            {
                if (!LuhnValid(sSerial))
                {
                    sError = "ERROR: LUHN digit error";
                    _logger.LogError("{Error} - Numero Medidor Incorrecto(1).", sError);
                }
                else
                {
                    if (sSerial.Length == 11)
                        sMeterPan = "600727" + sSerial;
                    if (sSerial.Length == 13)
                        sMeterPan = "0000" + sSerial;
                    sMeterPan = sMeterPan + (char)LUHN(sMeterPan, 18);
                }
            }
            else
            {
                if (sSerial.Length == 18)
                {
                    int iPosIni = 0;
                    int iTam = 11;
                    if (sSerial.StartsWith("600727"))
                    {
                        iPosIni = 6;
                        iTam = 11;
                    }
                    if (sSerial.StartsWith("0000"))
                    {
                        iPosIni = 4;
                        iTam = 13;
                    }
                    sMeterPan = sSerial.Substring(iPosIni, iTam);
                    if (!LuhnValid(sSerial.Substring(iPosIni, iTam)))
                    {
                        sError = "ERROR: LUHN digit error";
                        _logger.LogError("Numero Medidor Incorrecto(2). {Error}", sError);
                    }
                    else if (!LuhnValid(sSerial))
                    {
                        sError = "ERROR: LUHN2 digit error";
                        _logger.LogError("Numero Medidor Incorrecto(3). {Error}", sError);
                    }
                }
                else
                {
                    sError = "ERROR: Numero Medidor Incorrecto.";
                    _logger.LogError("{Error}", sError);
                }
            }
            sMeterPanResp = sMeterPan;
            return sMeterPanResp;
        }

        public string MeterPanVerSts(string sSerial, out string sError)
        {
            string sMeterPanResp = "";
            string sMeterPan = MeterPan(sSerial, out sError);
            sMeterPanResp = Text(sMeterPan);
            _logger.LogInformation("Serial: [{Serial}] MeterPanVer: [{MeterPanVer}]", sSerial, sMeterPanResp);
            return sMeterPanResp;
        }

        public string Text(string sText)
        {
            string sTextResp = "";
            if (bVerSts == 4)
            {
                sTextResp = sText;
            }
            if (bVerSts == 6)
            {
                sTextResp = "P" + sText;
                sTextResp = AgregaFS(sTextResp);
            }
            return sTextResp;
        }

        public string Numeric(string sNum)
        {
            string sNumResp = "";
            if (bVerSts == 4)
            {
                sNumResp = "" + (Convert.ToInt32(sNum)).ToString("D2");
            }
            if (bVerSts == 6)
            {
                sNumResp = "N" + (Convert.ToInt32(sNum)).ToString();
                sNumResp = AgregaFS(sNumResp);
            }
            return sNumResp;
        }

        private string NumHex(string sNum, int iLen)
        {
            int iNum = 0;
            string hexValue;
            string sFormat = "X" + iLen.ToString();
            iNum = Convert.ToInt32(sNum);
            hexValue = "";
            if (bVerSts == 4)
                hexValue = "0".PadLeft(iLen, '0');
            if (bVerSts == 6)
                hexValue = AgregaFS("H00");
            if (bVerSts == 4)
                hexValue = iNum.ToString(sFormat);
            if (bVerSts == 6)
            {
                string sNumTemp = iNum.ToString("X");
                int iLenNumTemp = sNumTemp.Length;
                if ((iLenNumTemp == 1) || (iLenNumTemp == 3) || (iLenNumTemp == 5))
                    sNumTemp = "0" + sNumTemp;
                hexValue = AgregaFS("H" + sNumTemp);
            }
            _logger.LogInformation("NumOrig:{NumOrig} NumHex: {NumHex}", sNum, hexValue);
            return hexValue;
        }

        public float Multiplier(byte bClass, byte bSubClass)
        {
            float fResp = 1;
            if (bClass == 0)
            {
                if ((bSubClass == 0))
                    fResp = 10;
                if ((bSubClass == 2))
                    fResp = 10;
                if (bSubClass >= 4)
                    fResp = 100000;
            }
            return fResp;
        }

        public string ValueAbs(string sValorOrig, out string sError)
        {
            float fValorBase;
            float fExponente;
            float fNumResultado = 0;
            bool boolNegativo = false;
            string Resultado;
            string sValor;
            CultureInfo cultures = new CultureInfo("en-US");
            sError = "OK";
            Resultado = "0";
            sValor = sValorOrig.ToUpper();
            sValor = sValor.Replace(" ", "");
            sValor = sValor.Replace("K", "000");
            sValor = sValor.Replace(".", ",");
            if (sValor.StartsWith("0X"))
            {
                Resultado = sValor.Substring(2);
            }
            else
            {
                sValor = ValueValid(sValor);
                boolNegativo = false;
                if (sValor.StartsWith("-"))
                {
                    boolNegativo = true;
                    sValor = sValor.Substring(1);
                }
                try
                {
                    fValorBase = Convert.ToSingle(sValor, cultures);
                    string sNumResta = "1";
                    float fNumCompareAnt = 0;
                    float fNumCompare = 0x4000;
                    Resultado = "";
                    float fValorBaseIni = fValorBase;
                    float fExpValor = 1;
                    fExponente = 0;
                    while (fValorBase >= fNumCompare)
                    {
                        fExponente++;
                        fExpValor = fExpValor * 10;
                        fNumCompareAnt = fNumCompare;
                        sNumResta = sNumResta + "1";
                        fNumCompare = Convert.ToSingle(sNumResta, cultures) * 0x4000;
                    }
                    if (fExponente > 31)
                    {
                        sError = "ERROR: TOO BIG NUMBER";
                        Resultado = "0";
                    }
                    else
                    {
                        fNumResultado = fValorBase;
                        if (fExponente > 0)
                        {
                            fValorBase = (fValorBase - fNumCompareAnt);
                            fValorBaseIni = fValorBase;
                            fValorBase = (int)(fValorBase / fExpValor);
                            float fValorTmp = fValorBase;
                            fValorTmp = fValorTmp * fExpValor;
                            if ((fValorBaseIni != fValorTmp) && (boolNegativo == false))
                                fValorBase++;
                            fNumResultado = ((int)fExponente * 0x4000) + (int)fValorBase;
                        }
                        if (boolNegativo)
                            fNumResultado += 0x080000;
                        if (fNumResultado > 0xFFFF)
                            Resultado = ((int)(fNumResultado)).ToString("X6");
                        else
                        {
                            if (fNumResultado > 0xFF)
                                Resultado = ((int)(fNumResultado)).ToString("X4");
                            else
                                Resultado = ((int)(fNumResultado)).ToString("X2");
                        }
                    }
                }
                catch (Exception ex)
                {
                    sError = "ERROR: Value Format Invalid " + ex;
                    Resultado = "0";
                }
            }
            if (bVerSts == 6)
                Resultado = AgregaFS("H" + Resultado);
            _logger.LogInformation("Valor ABS ValorOrig: {ValorOrig} Valor: {Valor} Resultado: {Resultado} Respuesta: {Respuesta}", sValorOrig, sValor, Resultado, sError);
            return Resultado;
        }

        private string ValueValid(string sValue)
        {
            int iCont;
            int iLen = sValue.Length;
            string sResp = "";
            for (iCont = 0; iCont < iLen; iCont++)
            {
                if ((sValue[iCont] > '9') && (sValue[iCont] != 'E'))
                {
                    iLen = iCont;
                }
            }
            for (iCont = 0; iCont < iLen; iCont++)
            {
                sResp = sResp + sValue[iCont].ToString();
            }
            return sResp;
        }

        public string MantisaFloat(string sValorOrig, float fMultiplicador, out string sError)
        {
            float fValorBase;
            float fExponente;
            float fNumResultado = 0;
            bool boolNegativo = false;
            string Resultado;
            string sValor;
            float fValor;
            CultureInfo cultures = new CultureInfo("en-US");
            Resultado = "0";
            sValor = sValorOrig.ToUpper();
            sValor = sValor.Replace(" ", "");
            if (!sValor.Contains("."))
                sValor = sValor.Replace(",", ".");
            sError = "OK";
            if (sValor.StartsWith("0X"))
            {
                Resultado = sValor.Substring(2);
            }
            else
            {
                sValor = ValueValid(sValor);
                boolNegativo = false;
                if (sValor.StartsWith("-"))
                {
                    boolNegativo = true;
                    sValor = sValor.Substring(1);
                }
                try
                {
                    fValor = Convert.ToSingle(sValor, cultures);
                    fValor = fMultiplicador * fValor;
                    if (fValor > 16383)
                    {
                        string sNumResta = "1";
                        float fNumCompareAnt = 0;
                        float fNumCompare = 0x4000;
                        fValorBase = fValor;
                        float fValorBaseIni = fValorBase;
                        float fExpValor = 1;
                        fExponente = 0;
                        while (fValorBase >= fNumCompare)
                        {
                            fExponente++;
                            fExpValor = fExpValor * 10;
                            fNumCompareAnt = fNumCompare;
                            sNumResta = sNumResta + "1";
                            fNumCompare = Convert.ToSingle(sNumResta, cultures) * 0x4000;
                        }
                        if (fExponente > 31)
                        {
                            sError = "ERROR: TOO BIG NUMBER";
                            Resultado = "0";
                        }
                        else
                        {
                            fNumResultado = fValorBase;
                            if (fExponente > 0)
                            {
                                fValorBase = (fValorBase - fNumCompareAnt);
                                fValorBaseIni = fValorBase;
                                fValorBase = (int)(fValorBase / fExpValor);
                                float fValorTmp = fValorBase;
                                fValorTmp = fValorTmp * fExpValor;
                                if ((fValorBaseIni != fValorTmp) && (boolNegativo == false))
                                    fValorBase++;
                                fNumResultado = ((int)fExponente * 0x4000) + (int)fValorBase;
                            }
                        }
                    }
                    else
                        fNumResultado = fValor;
                    if ((bVerSts == 0) || (bVerSts == 4))
                    {
                        if (boolNegativo)
                            fNumResultado += 0x8000;
                        Resultado = ((int)(fNumResultado)).ToString("X4");
                    }
                    if (bVerSts == 6)
                    {
                        if (boolNegativo)
                            fNumResultado += 0x080000;
                        if (fNumResultado > 0xFFFF)
                            Resultado = ((int)(fNumResultado)).ToString("X6");
                        else
                        {
                            if (fNumResultado > 0xFF)
                                Resultado = ((int)(fNumResultado)).ToString("X4");
                            else
                                Resultado = ((int)(fNumResultado)).ToString("X2");
                        }
                    }
                }
                catch (Exception ex)
                {
                    sError = "ERROR: Value Format Invalid " + ex;
                    Resultado = "0";
                }
            }
            if (bVerSts == 6)
                Resultado = AgregaFS("H" + Resultado);
            _logger.LogInformation("Transfer Amount ValorOrig: {ValorOrig} Valor: {Valor} Resultado: {Resultado} Respuesta: {Respuesta}", sValorOrig, sValor, Resultado, sError);
            return Resultado;
        }

        public string CreaBloqueSTS(string sMensaje)
        {
            string sMenResp;
            string sCrc16 = "";
            int iLenMenResp;
            int iCrc16;
            sMenResp = sMensaje;
            if ((sMensaje.StartsWith("GL?")) || (sMensaje.StartsWith("SM?")))
                sMenResp = sMensaje;
            else
                sMenResp = "SM?" + sMensaje;
            iLenMenResp = sMenResp.Length;
            iCrc16 = crc16(sMenResp, iLenMenResp);
            sCrc16 = iCrc16.ToString("X4");
            sMenResp += sCrc16 + (char)0x0D;
            return sMenResp;
        }

        public byte[] MensajeIP(string sMensaje)
        {
            int iLargoMens = 0;
            byte[] sbResp = Encoding.ASCII.GetBytes(" " + sMensaje);
            iLargoMens = sMensaje.Length + 6;
            if (iLargoMens > 0xFF)
            {
                sbResp[0] = (byte)(iLargoMens / 0x100);
                sbResp[1] = (byte)(iLargoMens & 0xFF);
            }
            else
            {
                sbResp[0] = 0X00;
                sbResp[1] = (byte)(iLargoMens);
            }
            sbResp[2] = 0XED;
            sbResp[3] = 0XF1;
            sbResp[4] = 0X2B;
            sbResp[5] = 0X00;
            sbResp[6] = 0XFE;
            sbResp[7] = 0XED;
            string sLog = "Header: [ " + CadenaHEXLen(sbResp, 8) + " ] Mensaje: [ " + sMensaje + " ] ";
            _logger.LogInformation("{LogMessage}", sLog);
            return sbResp;
        }

        private string CadenaHEXLen(byte[] TramaHEX, int iLen)
        {
            if (TramaHEX == null)
                return "";
            if (iLen <= 0)
                iLen = TramaHEX.Length;
            string cadena = "";
            for (int ix = 0; ix < iLen; ix++)
                cadena += "$" + TramaHEX[ix].ToString("X").PadLeft(2, '0');
            return cadena;
        }
    }

}
