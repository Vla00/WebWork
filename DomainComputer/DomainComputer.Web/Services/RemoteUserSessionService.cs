using DomainComputer.Web.Models;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace DomainComputer.Web.Services
{
    public class RemoteUserSessionService
    {
        private const int LOGON32_LOGON_NEW_CREDENTIALS = 9;
        private const int LOGON32_PROVIDER_WINNT50 = 3;

        private const int WTSWinStationName = 6;

        private const int WTSUserName = 5;
        private const int WTSDomainName = 7;
        private const int WTSClientName = 10;

        private const int WTSSessionInfoEx = 25;

        public List<ComputerUserSession> GetSessions(
            string computerName,
            NetworkCredential credential)
        {
            var result = new List<ComputerUserSession>();

            var userName = credential.UserName;
            var domain = credential.Domain ?? "";

            if (string.IsNullOrWhiteSpace(domain) &&
                userName.Contains('\\'))
            {
                var parts = userName.Split('\\', 2);
                domain = parts[0];
                userName = parts[1];
            }

            if (string.IsNullOrWhiteSpace(domain) &&
                userName.Contains('@'))
            {
                var parts = userName.Split('@', 2);
                userName = parts[0];
                domain = parts[1];
            }

            if (!LogonUser(
                    userName,
                    domain,
                    credential.Password,
                    LOGON32_LOGON_NEW_CREDENTIALS,
                    LOGON32_PROVIDER_WINNT50,
                    out var token))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "Не удалось создать сетевой контекст учётной записи.");
            }

            using (token)
            {
                WindowsIdentity.RunImpersonated(
                    token,
                    () =>
                    {
                        var server = WTSOpenServer(computerName);

                        if (server == IntPtr.Zero)
                            throw new Win32Exception(
                                Marshal.GetLastWin32Error(),
                                "Не удалось открыть WTS-соединение.");

                        try
                        {
                            if (!WTSEnumerateSessions(
                                    server,
                                    0,
                                    1,
                                    out var sessionPtr,
                                    out var count))
                            {
                                throw new Win32Exception(
                                    Marshal.GetLastWin32Error(),
                                    "Не удалось получить список сеансов WTS.");
                            }

                            try
                            {
                                var size = Marshal.SizeOf<WTS_SESSION_INFO>();

                                for (var i = 0; i < count; i++)
                                {
                                    var ptr = IntPtr.Add(sessionPtr, i * size);

                                    var session = Marshal.PtrToStructure<WTS_SESSION_INFO>(ptr);

                                    var sessionUser = QuerySessionString(
                                        server,
                                        session.SessionID,
                                        WTSUserName);

                                    if (string.IsNullOrWhiteSpace(sessionUser))
                                        continue;

                                    var sessionDomain = QuerySessionString(
                                        server,
                                        session.SessionID,
                                        WTSDomainName);

                                    var clientName = QuerySessionString(
                                        server,
                                        session.SessionID,
                                        WTSClientName);

                                    result.Add(new ComputerUserSession
                                    {
                                        ComputerName = computerName,
                                        UserName = sessionUser,
                                        Domain = sessionDomain,
                                        FullName = string.IsNullOrWhiteSpace(sessionDomain)
                                            ? sessionUser
                                            : $@"{sessionDomain}\{sessionUser}",

                                        LogonId = (ulong)session.SessionID,
                                        LogonType = (int)session.State,
                                        LogonTypeName = GetStateName(session.State),

                                        SessionName = QuerySessionString(server, session.SessionID, WTSWinStationName),
                                        ClientName = clientName,
                                        ClientAddress = null,
                                        AuthenticationPackage = null,
                                        StartTime = QueryLogonTime(server, session.SessionID)
                                    });
                                }
                            }
                            finally
                            {
                                WTSFreeMemory(sessionPtr);
                            }
                        }
                        finally
                        {
                            WTSCloseServer(server);
                        }
                    });

                return result
                    .OrderBy(x => x.UserName)
                    .ThenBy(x => x.LogonId)
                    .ToList();
            }
        }    
                

        private static string? QuerySessionString(
            IntPtr server,
            int sessionId,
            int informationClass)
        {
            if (!WTSQuerySessionInformation(
                    server,
                    sessionId,
                    informationClass,
                    out var buffer,
                    out var bytesReturned))
            {
                return null;
            }

            try
            {
                if (buffer == IntPtr.Zero || bytesReturned <= 2)
                    return null;

                return Marshal.PtrToStringUni(buffer);
            }
            finally
            {
                WTSFreeMemory(buffer);
            }
        }

        private static string GetStateName(WTS_CONNECTSTATE_CLASS state)
        {
            return state switch
            {
                WTS_CONNECTSTATE_CLASS.WTSActive => "Активен",
                WTS_CONNECTSTATE_CLASS.WTSConnected => "Подключён",
                WTS_CONNECTSTATE_CLASS.WTSConnectQuery => "Подключение",
                WTS_CONNECTSTATE_CLASS.WTSShadow => "Shadow",
                WTS_CONNECTSTATE_CLASS.WTSDisconnected => "Отключён",
                WTS_CONNECTSTATE_CLASS.WTSIdle => "Простой",
                WTS_CONNECTSTATE_CLASS.WTSListen => "Прослушивание",
                WTS_CONNECTSTATE_CLASS.WTSReset => "Сброс",
                WTS_CONNECTSTATE_CLASS.WTSDown => "Не работает",
                WTS_CONNECTSTATE_CLASS.WTSInit => "Инициализация",
                _ => "Неизвестно"
            };
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WTS_SESSION_INFO
        {
            public int SessionID;
            public IntPtr pWinStationName;
            public WTS_CONNECTSTATE_CLASS State;
        }

        private enum WTS_CONNECTSTATE_CLASS
        {
            WTSActive,
            WTSConnected,
            WTSConnectQuery,
            WTSShadow,
            WTSDisconnected,
            WTSIdle,
            WTSListen,
            WTSReset,
            WTSDown,
            WTSInit
        }

        [DllImport("advapi32.dll", SetLastError = true,
            CharSet = CharSet.Unicode)]
        private static extern bool LogonUser(
            string lpszUsername,
            string lpszDomain,
            string lpszPassword,
            int dwLogonType,
            int dwLogonProvider,
            out SafeAccessTokenHandle phToken);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WTSINFOEX
        {
            public uint Level;
            public WTSINFOEX_LEVEL1 Data;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WTSINFOEX_LEVEL1
        {
            public uint SessionId;
            public WTS_CONNECTSTATE_CLASS SessionState;
            public int SessionFlags;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 33)]
            public string WinStationName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)]
            public string UserName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 18)]
            public string DomainName;

            public long LogonTime;
            public long ConnectTime;
            public long DisconnectTime;
            public long LastInputTime;
            public long CurrentTime;

            public uint IncomingBytes;
            public uint OutgoingBytes;
            public uint IncomingFrames;
            public uint OutgoingFrames;
            public uint IncomingCompressedBytes;
            public uint OutgoingCompressedBytes;
        }

        private static DateTime? QueryLogonTime(
    IntPtr server,
    int sessionId)
        {
            if (!WTSQuerySessionInformation(
                    server,
                    sessionId,
                    WTSSessionInfoEx,
                    out var buffer,
                    out var bytesReturned))
            {
                return null;
            }

            try
            {
                if (buffer == IntPtr.Zero ||
                    bytesReturned < Marshal.SizeOf<WTSINFOEX>())
                {
                    return null;
                }

                var info = Marshal.PtrToStructure<WTSINFOEX>(buffer);

                if (info.Level != 1)
                    return null;

                var logonTime = info.Data.LogonTime;

                if (logonTime <= 0)
                    return null;

                return DateTime
                    .FromFileTimeUtc(logonTime)
                    .ToLocalTime();
            }
            finally
            {
                WTSFreeMemory(buffer);
            }
        }

        [DllImport("wtsapi32.dll", SetLastError = true,
            CharSet = CharSet.Unicode)]
        private static extern IntPtr WTSOpenServer(string pServerName);

        [DllImport("wtsapi32.dll")]
        private static extern void WTSCloseServer(IntPtr hServer);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSEnumerateSessions(
            IntPtr hServer,
            int Reserved,
            int Version,
            out IntPtr ppSessionInfo,
            out int pCount);

        [DllImport("wtsapi32.dll", SetLastError = true,
            CharSet = CharSet.Unicode)]
        private static extern bool WTSQuerySessionInformation(
            IntPtr hServer,
            int sessionId,
            int wtsInfoClass,
            out IntPtr ppBuffer,
            out int pBytesReturned);

        [DllImport("wtsapi32.dll")]
        private static extern void WTSFreeMemory(IntPtr pMemory);
    }
}
