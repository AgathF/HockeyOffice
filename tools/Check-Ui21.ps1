# Run WinForms on a temporary desktop without taking focus from the user.
param([ValidateSet('matrix','quick','tables','views','awards','players','market','calendar','roles','scouting')][string]$Mode='matrix',[string]$Snapshot)
$ErrorActionPreference='Stop'
if($Snapshot){$Snapshot=(Resolve-Path -LiteralPath $Snapshot).Path}
Push-Location (Split-Path $PSScriptRoot)
try {
    if (-not ('HiddenUi21' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.ComponentModel;

public static class HiddenUi21
{
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct Startup {
        public int size;
        public string reserved,desktop,title;
        public int x,y,width,height,cols,rows,attributes,flags;
        public short show,cb;
        public IntPtr bytes,input,output,error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public IntPtr process,thread; public int pid,tid; }
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr security);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h,out int code);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcess(string app,string cmd,IntPtr sa,IntPtr ta,bool inherit,uint flags,
        IntPtr env,string cwd,ref Startup si,out Info info);

    public static int Run(string app,string args,string cwd)
    {
        var si=new Startup{size=Marshal.SizeOf(typeof(Startup)),desktop="HO"+Guid.NewGuid().ToString("N")};
        var h=CreateDesktop(si.desktop,IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
        if(h==IntPtr.Zero)throw new Win32Exception();
        try {
            Info i;
            if(!CreateProcess(app,"\""+app+"\" "+args,IntPtr.Zero,IntPtr.Zero,false,0x08000000,
                IntPtr.Zero,cwd,ref si,out i))throw new Win32Exception();
            try {
                int code;
                if(WaitForSingleObject(i.process,150000)!=0 || !GetExitCodeProcess(i.process,out code))
                    throw new Exception("Test timed out or failed to start.");
                return code;
            } finally {CloseHandle(i.process);CloseHandle(i.thread);}
        } finally {CloseDesktop(h);}
    }
}
'@
    }
    .\build.ps1 -Study HockeyOffice.Ui21
    $log=Join-Path $PWD "artifacts\ui21-$([guid]::NewGuid().ToString('N')).log"
    $arguments="""$log"" $Mode"
    if($Snapshot){
        $copy=Join-Path $PWD "artifacts\ui-slot-$([guid]::NewGuid().ToString('N')).xml"
        Copy-Item -LiteralPath $Snapshot -Destination $copy
        $arguments+=" ""$copy"""
    }
    $code=[HiddenUi21]::Run((Resolve-Path .\artifacts\tests\Study.exe).Path,$arguments,$PWD.Path)
    Get-Content -LiteralPath $log
    if($code){throw "UI checks failed ($code)"}
} finally {Pop-Location}
