#requires -Version 7.2
param([string]$Browser = "${env:ProgramFiles}\Google\Chrome\Application\chrome.exe")
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$work=(New-Item -ItemType Directory -Path "$root/artifacts/feedback-$([guid]::NewGuid().ToString('N'))").FullName
$file=Join-Path $work 'feedback.html'
$tests=@'
<script>
try {
 function ok(result){if(!result)throw new Error('test failed')}
 ok(checks.length===10 && !problems.length && by('progress').value===0);
 start[4].value='Клуб <тест>';
 checks[1][0].selectedIndex=2;checks[1][1].value='Сортировка';
 checks[3][0].selectedIndex=4;
 by('add').click();by('add').click();
 problems[0].fields[0].value='Пример ошибки';
 problems[1].fields[5].value='Строка 1\nСтрока 2';
 end[1].value='4';
 const data=JSON.stringify(snapshot());
 const before=report();
 ok(before.includes('Проверено 1 из 9') && before.includes('Проблема №2') && before.includes('Сортировка'));
 start[4].value='';dirty=false;restore(JSON.parse(data));
 ok(report()===before && JSON.stringify(snapshot())===data);
 let bad=false;try{restore({version:'1'})}catch{bad=true}
 ok(bad && report()===before && !document.querySelector('тест'));
 let exports=[];
 HTMLAnchorElement.prototype.click=function(){exports.push(this.download)};
 by('draft').click();by('report').click();
 ok(exports[0].endsWith('.json') && exports[1].endsWith('.txt'));
 window.dispatchEvent(new Event('beforeprint'));
 ok(by('output').textContent===before);
 window.confirm=()=>true;
 problems[0].card.querySelector('button').click();
 ok(problems.length===1 && problems[0].title.textContent==='Проблема №1');
 ok(document.documentElement.scrollWidth<=innerWidth);
 dirty=false;document.body.dataset.result='passed';
} catch(e){document.body.dataset.result='failed '+e.stack}
</script>
'@
$html=[IO.File]::ReadAllText("$root/HockeyOffice-042-Feedback.html")
[IO.File]::WriteAllText($file,$html.Replace('</body>',$tests+'</body>'))
foreach($width in 390,1280){
    $log="$work/$width.txt"
    $arguments=@('--headless=new','--no-first-run','--disable-background-networking','--disable-sync','--disable-extensions',
        '--disable-gpu',"--window-size=$width,900","--user-data-dir=`"$work/profile$width`"",'--dump-dom',([uri]$file).AbsoluteUri)
    $proc=Start-Process -FilePath $Browser -WindowStyle Hidden -ArgumentList $arguments -PassThru -Wait -RedirectStandardOutput $log -RedirectStandardError "$work/$width.err"
    if($proc.ExitCode -or !(Select-String -Quiet -SimpleMatch '<body data-result="passed"' -Path $log)){
        throw "Feedback UI failed at $width. Check $log"
    }
    "PASS feedback $width, draft, report, print, cards, invalid input"
}
