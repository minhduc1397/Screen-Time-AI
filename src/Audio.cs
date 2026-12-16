// Which processes are playing sound right now (Windows Core Audio, default speakers).
// Used so that watching a video or playing with a gamepad, without touching the mouse or
// keyboard, still counts as use. Only called while there has been no input for a while.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

static class Audio
{
    // process ids with an active audio session whose level is above silence
    public static List<uint> LoudPids()
    {
        var res = new List<uint>();
        object en = null, dev = null, mgr = null, sessions = null;
        try
        {
            en = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            IMMDevice d;
            if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(0 /* render */, 1 /* multimedia */, out d) != 0 || d == null) return res;
            dev = d;
            var iid = typeof(IAudioSessionManager2).GUID;
            if (d.Activate(ref iid, 1 /* CLSCTX_INPROC_SERVER */, IntPtr.Zero, out mgr) != 0 || mgr == null) return res;
            IAudioSessionEnumerator se;
            if (((IAudioSessionManager2)mgr).GetSessionEnumerator(out se) != 0 || se == null) return res;
            sessions = se;
            int n;
            if (se.GetCount(out n) != 0) return res;
            for (int i = 0; i < n; i++)
            {
                IAudioSessionControl2 c;
                if (se.GetSession(i, out c) != 0 || c == null) continue;
                try
                {
                    int state; uint pid; float peak;
                    if (c.GetState(out state) == 0 && state == 1 /* active */ &&
                        c.GetProcessId(out pid) == 0 && pid != 0 &&
                        ((IAudioMeterInformation)c).GetPeakValue(out peak) == 0 && peak > 0.0005f)
                        res.Add(pid);
                }
                catch { }
                finally { Marshal.ReleaseComObject(c); }
            }
        }
        catch { }
        finally
        {
            foreach (var o in new[] { sessions, mgr, dev, en })
                if (o != null) try { Marshal.ReleaseComObject(o); } catch { }
        }
        return res;
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        // IAudioSessionControl
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr context);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr context);
        [PreserveSig] int GetGroupingParam(out Guid param);
        [PreserveSig] int SetGroupingParam(IntPtr param, IntPtr context);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
        // IAudioSessionControl2
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }
}
