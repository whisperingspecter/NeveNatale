namespace NeveNatale.Musica
{
    // volume istantaneo dell'uscita audio di Windows (per far ballare luci ed equalizzatore)
    static class AudioMeter
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float v);
        }

        static IAudioMeterInformation meter;
        static double nextTry, refreshAt;

        public static float Peak(double now)
        {
            if (meter != null && now > refreshAt) meter = null;   // segue il cambio cuffie/casse
            if (meter == null)
            {
                if (now < nextTry) return 0;
                nextTry = now + 5;
                try
                {
                    var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                    IMMDevice dev;
                    if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return 0;
                    Guid iid = typeof(IAudioMeterInformation).GUID;
                    object o;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return 0;
                    meter = (IAudioMeterInformation)o;
                    refreshAt = now + 15;
                }
                catch { return 0; }
            }
            try
            {
                float v;
                if (meter.GetPeakValue(out v) != 0) { meter = null; return 0; }
                return v;
            }
            catch { meter = null; return 0; }
        }
    }
}
