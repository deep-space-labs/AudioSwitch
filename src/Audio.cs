using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AudioSwitch
{
    [StructLayout(LayoutKind.Sequential)]
    struct PROPERTYKEY { public Guid fmtid; public int pid; }

    [StructLayout(LayoutKind.Explicit)]
    struct PROPVARIANT
    {
        [FieldOffset(0)] public short vt;
        [FieldOffset(8)] public IntPtr ptr;
        [FieldOffset(16)] public IntPtr pad;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorCom { }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    class PolicyConfigClient { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore props);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr ctx);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr ctx);
        [PreserveSig] int GetGroupingParam(out Guid param);
        [PreserveSig] int SetGroupingParam(IntPtr param, IntPtr ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat();
        [PreserveSig] int GetDeviceFormat();
        [PreserveSig] int ResetDeviceFormat();
        [PreserveSig] int SetDeviceFormat();
        [PreserveSig] int GetProcessingPeriod();
        [PreserveSig] int SetProcessingPeriod();
        [PreserveSig] int GetShareMode();
        [PreserveSig] int SetShareMode();
        [PreserveSig] int GetPropertyValue();
        [PreserveSig] int SetPropertyValue();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }

    // Undocumented per-app routing interface (the one the Windows volume mixer uses).
    [ComImport, Guid("ab3d4648-e242-459f-b02f-541c70306324"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
    interface IAudioPolicyConfigNew
    {
        int P1(); int P2(); int P3(); int P4(); int P5(); int P6(); int P7(); int P8(); int P9(); int P10();
        int P11(); int P12(); int P13(); int P14(); int P15(); int P16(); int P17(); int P18(); int P19();
        [PreserveSig] int SetPersistedDefaultAudioEndpoint(uint pid, int flow, int role, IntPtr deviceId);
        [PreserveSig] int GetPersistedDefaultAudioEndpoint(uint pid, int flow, int role, [MarshalAs(UnmanagedType.HString)] out string deviceId);
        [PreserveSig] int ClearAllPersistedApplicationDefaultEndpoints();
    }

    [ComImport, Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
    interface IAudioPolicyConfigOld
    {
        int P1(); int P2(); int P3(); int P4(); int P5(); int P6(); int P7(); int P8(); int P9(); int P10();
        int P11(); int P12(); int P13(); int P14(); int P15(); int P16(); int P17(); int P18(); int P19();
        [PreserveSig] int SetPersistedDefaultAudioEndpoint(uint pid, int flow, int role, IntPtr deviceId);
        [PreserveSig] int GetPersistedDefaultAudioEndpoint(uint pid, int flow, int role, [MarshalAs(UnmanagedType.HString)] out string deviceId);
        [PreserveSig] int ClearAllPersistedApplicationDefaultEndpoints();
    }

    class DeviceInfo
    {
        public string Id, Desc, Iface, FullName;
    }

    class AppInfo
    {
        public string Key;          // exe path, or "pid:N"
        public string Path;
        public List<uint> Pids = new List<uint>();
        public List<object> Sessions = new List<object>();
        public string DeviceId;     // per-app routing target, null = follows the default device
        public bool Active, Muted;
        public float Volume = 1f;
    }

    static class Audio
    {
        const string DevPrefix = @"\\?\SWD#MMDEVAPI#";
        const string RenderSuffix = "#{e6327cad-dcec-4949-ae8a-991e976a79d2}";

        static IMMDeviceEnumerator en;
        static IAudioPolicyConfigNew polNew;
        static IAudioPolicyConfigOld polOld;
        static bool polTried;
        static Guid ctx = Guid.Empty;
        static readonly uint self = (uint)Process.GetCurrentProcess().Id;

        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);
        [DllImport("combase.dll", PreserveSig = false)]
        static extern void RoGetActivationFactory([MarshalAs(UnmanagedType.HString)] string classId, [In] ref Guid iid, [Out, MarshalAs(UnmanagedType.IInspectable)] out object factory);
        [DllImport("combase.dll")] static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string src, uint len, out IntPtr hstring);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr hstring);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);

        static IMMDeviceEnumerator En
        {
            get { if (en == null) en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom(); return en; }
        }

        static void Rel(object o)
        {
            if (o != null) { try { Marshal.ReleaseComObject(o); } catch { } }
        }

        static string Prop(IPropertyStore ps, string fmtid, int pid)
        {
            PROPERTYKEY k; k.fmtid = new Guid(fmtid); k.pid = pid;
            PROPVARIANT v;
            if (ps.GetValue(ref k, out v) != 0) return "";
            string s = v.vt == 31 ? Marshal.PtrToStringUni(v.ptr) : "";
            PropVariantClear(ref v);
            return s ?? "";
        }

        public static List<DeviceInfo> GetDevices()
        {
            var list = new List<DeviceInfo>();
            IMMDeviceCollection col;
            if (En.EnumAudioEndpoints(0, 1, out col) != 0) return list;
            int n; col.GetCount(out n);
            for (int i = 0; i < n; i++)
            {
                IMMDevice d;
                if (col.Item(i, out d) != 0) continue;
                var info = new DeviceInfo();
                d.GetId(out info.Id);
                IPropertyStore ps;
                if (d.OpenPropertyStore(0, out ps) == 0)
                {
                    info.Desc = Prop(ps, "a45c254e-df1c-4efd-8020-67d146a850e0", 2);
                    info.Iface = Prop(ps, "026e516e-b814-414b-83cd-856d6fef4822", 2);
                    info.FullName = Prop(ps, "a45c254e-df1c-4efd-8020-67d146a850e0", 14);
                    Rel(ps);
                }
                Rel(d);
                if (info.Id != null) list.Add(info);
            }
            Rel(col);
            return list;
        }

        public static string GetDefaultId()
        {
            IMMDevice d;
            if (En.GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) return null;
            string id; d.GetId(out id);
            Rel(d);
            return id;
        }

        public static int SetDefault(string id)
        {
            var pc = (IPolicyConfig)new PolicyConfigClient();
            int hr = 0;
            for (int role = 0; role < 3; role++) { int r = pc.SetDefaultEndpoint(id, role); if (r != 0) hr = r; }
            Rel(pc);
            return hr;
        }

        static void InitPolicy()
        {
            if (polTried) return;
            polTried = true;
            object o;
            try
            {
                Guid iid = typeof(IAudioPolicyConfigNew).GUID;
                RoGetActivationFactory("Windows.Media.Internal.AudioPolicyConfig", ref iid, out o);
                polNew = (IAudioPolicyConfigNew)o;
                return;
            }
            catch { }
            try
            {
                Guid iid = typeof(IAudioPolicyConfigOld).GUID;
                RoGetActivationFactory("Windows.Media.Internal.AudioPolicyConfig", ref iid, out o);
                polOld = (IAudioPolicyConfigOld)o;
            }
            catch { }
        }

        public static bool RoutingAvailable
        {
            get { InitPolicy(); return polNew != null || polOld != null; }
        }

        public static string GetAppDevice(uint pid)
        {
            InitPolicy();
            string s = null; int hr = -1;
            try
            {
                if (polNew != null) hr = polNew.GetPersistedDefaultAudioEndpoint(pid, 0, 1, out s);
                else if (polOld != null) hr = polOld.GetPersistedDefaultAudioEndpoint(pid, 0, 1, out s);
            }
            catch { return null; }
            if (hr != 0 || string.IsNullOrEmpty(s)) return null;
            if (s.StartsWith(DevPrefix)) s = s.Substring(DevPrefix.Length);
            if (s.EndsWith(RenderSuffix)) s = s.Substring(0, s.Length - RenderSuffix.Length);
            return s;
        }

        // id == null hands the app back to the default device.
        public static bool SetAppDevice(uint pid, string id)
        {
            InitPolicy();
            IntPtr h = IntPtr.Zero;
            if (id != null)
            {
                string full = DevPrefix + id + RenderSuffix;
                WindowsCreateString(full, (uint)full.Length, out h);
            }
            bool ok = true;
            try
            {
                for (int role = 0; role < 2; role++)
                {
                    int hr = -1;
                    if (polNew != null) hr = polNew.SetPersistedDefaultAudioEndpoint(pid, 0, role, h);
                    else if (polOld != null) hr = polOld.SetPersistedDefaultAudioEndpoint(pid, 0, role, h);
                    if (hr != 0) ok = false;
                }
            }
            catch { ok = false; }
            if (h != IntPtr.Zero) WindowsDeleteString(h);
            return ok;
        }

        static string ProcPath(uint pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return null;
            var sb = new StringBuilder(1024);
            int size = sb.Capacity;
            bool ok = QueryFullProcessImageName(h, 0, sb, ref size);
            CloseHandle(h);
            return ok ? sb.ToString() : null;
        }

        public static void Release(List<AppInfo> apps)
        {
            foreach (var a in apps)
            {
                foreach (var s in a.Sessions) Rel(s);
                a.Sessions.Clear();
            }
        }

        public static List<AppInfo> GetApps()
        {
            var map = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
            var list = new List<AppInfo>();
            IMMDeviceCollection col;
            if (En.EnumAudioEndpoints(0, 1, out col) != 0) return list;
            int n; col.GetCount(out n);
            Guid iid = typeof(IAudioSessionManager2).GUID;
            for (int i = 0; i < n; i++)
            {
                IMMDevice d;
                if (col.Item(i, out d) != 0) continue;
                object o;
                if (d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 && o != null)
                {
                    var mgr = (IAudioSessionManager2)o;
                    IAudioSessionEnumerator se;
                    if (mgr.GetSessionEnumerator(out se) == 0 && se != null)
                    {
                        int c; se.GetCount(out c);
                        for (int j = 0; j < c; j++)
                        {
                            object so;
                            if (se.GetSession(j, out so) != 0 || so == null) continue;
                            var c2 = so as IAudioSessionControl2;
                            var vol = so as ISimpleAudioVolume;
                            int st = 2; uint pid = 0;
                            if (c2 != null) { c2.GetState(out st); c2.GetProcessId(out pid); }
                            if (c2 == null || vol == null || st == 2 || pid == 0 || pid == self || c2.IsSystemSoundsSession() == 0)
                            {
                                Rel(so);
                                continue;
                            }
                            string path = ProcPath(pid);
                            if (path == null)
                            {
                                try { Process.GetProcessById((int)pid).Dispose(); }
                                catch { Rel(so); continue; }
                            }
                            string key = path ?? ("pid:" + pid);
                            AppInfo a;
                            bool first = !map.TryGetValue(key, out a);
                            if (first)
                            {
                                a = new AppInfo(); a.Key = key; a.Path = path;
                                map[key] = a; list.Add(a);
                            }
                            if (!a.Pids.Contains(pid)) a.Pids.Add(pid);
                            a.Sessions.Add(so);
                            if (first || (st == 1 && !a.Active))
                            {
                                vol.GetMasterVolume(out a.Volume);
                                vol.GetMute(out a.Muted);
                            }
                            if (st == 1) a.Active = true;
                        }
                        Rel(se);
                    }
                    Rel(mgr);
                }
                Rel(d);
            }
            Rel(col);
            foreach (var a in list) a.DeviceId = GetAppDevice(a.Pids[0]);
            return list;
        }

        public static void SetVolume(AppInfo a, float v)
        {
            a.Volume = v;
            foreach (var s in a.Sessions)
            {
                var vol = s as ISimpleAudioVolume;
                if (vol != null) vol.SetMasterVolume(v, ref ctx);
            }
        }

        public static void SetMute(AppInfo a, bool m)
        {
            a.Muted = m;
            foreach (var s in a.Sessions)
            {
                var vol = s as ISimpleAudioVolume;
                if (vol != null) vol.SetMute(m, ref ctx);
            }
        }
    }
}
