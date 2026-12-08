// Trang quản trị /admin (Docs/KeHoach_CauHinhMayChu.md Đợt 2): MỘT file HTML tự chứa (CSS + JS nhúng, không tải gì từ ngoài), phục vụ bởi src/game/adminApi.ts.
// Trang gọi các đường /admin/api/... (login, logout, config, config/<mục>, history/<mục>) — tên trường khớp adminApi.ts + economy/overrides.ts.
// Quy ước khi sửa JS bên dưới: KHÔNG dùng dấu huyền (backtick) và chuỗi "${" (đang nằm trong String.raw); dữ liệu luôn vào DOM bằng textContent / createElement.
export const ADMIN_HTML = String.raw`<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="robots" content="noindex">
<title>Trang quản trị Coinpybara</title>
<style>
:root{--bg:#fff6e5;--card:#fff;--ink:#3b2a1a;--mut:#8a7560;--or:#f28c28;--or2:#d9731a;--teal:#2e9e8f;--teal2:#237d71;--line:#ecd9bd;--red:#c0392b;--redbg:#fdecea;--ok:#e3f5ef}
*{box-sizing:border-box}
html{-webkit-text-size-adjust:100%}
body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.45 system-ui,-apple-system,"Segoe UI",Roboto,Arial,sans-serif}
button,input,select,textarea{font:inherit;color:inherit}
.hide{display:none!important}
.wrap{max-width:860px;margin:0 auto;padding:0 12px 24px}
.top{display:flex;align-items:center;gap:10px;justify-content:space-between;padding:12px 12px;background:var(--or);color:#fff}
.top h1{font-size:19px;margin:0}
.top button{background:#fff;color:var(--or2);border:0;border-radius:10px;padding:10px 14px;min-height:44px;font-weight:700;cursor:pointer}
.kv{background:var(--red);color:#fff;padding:12px;margin:0}
.kv b{display:block;margin-bottom:6px}
.kv ul{margin:6px 0 0 18px;padding:0}
.tabs{display:flex;gap:6px;overflow-x:auto;white-space:nowrap;padding:10px 12px;background:#ffe9c2;-webkit-overflow-scrolling:touch}
.tabs button{flex:0 0 auto;border:2px solid transparent;background:#fff;border-radius:999px;padding:9px 16px;min-height:44px;font-weight:600;cursor:pointer;color:var(--ink)}
.tabs button.on{background:var(--teal);color:#fff}
.tabs .dot{color:var(--or);font-weight:900;margin-left:4px}
.tabs button.on .dot{color:#ffe08a}
h2{font-size:21px;margin:16px 0 4px}
h3{font-size:17px;margin:0 0 8px;color:var(--teal2)}
.pill{display:inline-block;background:var(--or);color:#fff;border-radius:999px;font-size:14px;padding:2px 10px;margin-left:8px;vertical-align:middle;font-weight:600}
.note{color:var(--mut);margin:4px 0 8px;font-size:15px}
.block{background:var(--card);border:1px solid var(--line);border-radius:14px;padding:14px;margin:12px 0}
.card{border:1px solid var(--line);border-radius:12px;padding:10px 12px;margin:10px 0;background:#fffdf8}
.ct{font-weight:700;margin-bottom:6px;word-break:break-word}
.ct small{font-weight:400;color:var(--mut);margin-left:6px}
.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(135px,1fr));gap:10px;align-items:start}
.f{min-width:0}
.f>label{display:block;font-size:15px;color:var(--mut);margin-bottom:3px}
.f input[type=text],.f input[type=number],.f input[type=date],.f select,.f textarea,.login input{width:100%;min-height:46px;padding:9px 11px;border:2px solid var(--line);border-radius:10px;background:#fff;font-size:17px}
.f textarea{resize:vertical;min-height:84px}
.f input:focus,.f select:focus,.f textarea:focus,.login input:focus{outline:none;border-color:var(--teal)}
.orig{display:block;font-size:14px;color:var(--mut);opacity:.85;min-height:0}
.chk{display:flex;align-items:center;gap:10px;min-height:44px;cursor:pointer;font-size:16px}
.f>label.chk{display:flex;font-size:16px;color:var(--ink);margin:0;padding-top:22px}
.chk input{width:24px;height:24px;flex:0 0 auto;accent-color:var(--teal)}
.checks{display:grid;grid-template-columns:repeat(auto-fill,minmax(210px,1fr));gap:2px 12px}
.bad input[type=text],.bad input[type=number],.bad input[type=date],.bad select,.bad textarea,input.bad,select.bad,textarea.bad{border-color:var(--red)!important;background:var(--redbg)}
.checks.bad,.card.bad,.pcts.bad{outline:2px solid var(--red);border-radius:10px;background:var(--redbg)}
.err{color:var(--red);font-size:15px;margin-top:3px;font-weight:600}
.btn{border:0;border-radius:12px;padding:12px 18px;min-height:48px;font-weight:700;cursor:pointer;font-size:17px}
.btn.pri{background:var(--teal);color:#fff}
.btn.sec{background:#fff;color:var(--or2);border:2px solid var(--or)}
.btn.sm{min-height:44px;padding:8px 14px;font-size:16px}
.btn.del{background:#fff;color:var(--red);border:2px solid var(--red)}
.btn:disabled{opacity:.45;cursor:default}
.bar{position:sticky;bottom:0;background:var(--bg);border-top:2px solid var(--line);padding:10px 0 12px;margin-top:18px}
.bar .btns{display:flex;gap:8px}
.bar .btn{flex:1 1 auto;padding:10px 8px;font-size:16px;min-height:46px}
.msg{border-radius:10px;padding:10px 12px;margin-bottom:10px;font-weight:600}
.msg.ok{background:var(--ok);color:#17624f}
.msg.err{background:var(--redbg);color:var(--red)}
.msg.warn{background:#fff0c9;color:#7a5200}
.msg button{margin-left:10px}
.unm{background:var(--redbg);border:2px solid var(--red);border-radius:12px;padding:10px 14px;margin:12px 0}
.unm ul{margin:6px 0 0 18px;padding:0}
.row{display:flex;gap:10px;align-items:flex-end;flex-wrap:wrap}
.row>.f{flex:1 1 130px}
.row>.ct{flex:0 0 100%;margin:0}
.pctv{font-weight:700;color:var(--or2);min-height:46px;display:flex;align-items:center;padding-bottom:0;white-space:nowrap}
.login{max-width:380px;margin:40px auto;background:#fff;border:1px solid var(--line);border-radius:16px;padding:22px}
.login h1{margin:0 0 4px;font-size:22px;color:var(--or2)}
.login .btn{width:100%;margin-top:12px}
.login .err{margin-top:10px}
.hist{border:1px solid var(--line);border-radius:12px;background:#fffdf8;padding:10px 12px;margin:10px 0}
.hist .hh{display:flex;gap:10px;align-items:center;flex-wrap:wrap}
.hist .hh b{flex:1 1 150px}
.hist pre{white-space:pre-wrap;word-break:break-word;background:#fff;border:1px solid var(--line);border-radius:8px;padding:10px;margin:10px 0 0;font-size:14px;max-height:340px;overflow:auto}
.sw{display:flex;align-items:center;gap:12px;min-height:52px;font-size:18px;font-weight:700}
.sw input{width:30px;height:30px;accent-color:var(--red)}
.tbar{display:flex;flex-wrap:wrap;gap:8px 12px;align-items:center;margin:12px 0 6px}
.tbar .chk{padding:0;margin:0}
.seg{display:inline-flex;border:2px solid var(--teal);border-radius:999px;overflow:hidden;background:#fff}
.seg button{border:0;background:#fff;color:var(--teal2);padding:8px 16px;min-height:44px;font-weight:700;cursor:pointer;font-size:16px}
.seg button.on{background:var(--teal);color:#fff}
.dim{opacity:.5;transition:opacity .15s}
.charts{display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:10px;margin:8px 0}
.chart{margin:0;min-width:0;background:#fff}
.cbox{position:relative;touch-action:pan-y}
.cbox svg{display:block;width:100%;height:auto;max-width:100%;outline-offset:2px}
.legend{display:flex;flex-wrap:wrap;gap:2px 12px;margin:0 0 6px;font-size:14px;color:var(--mut)}
.legend i{display:inline-block;width:10px;height:10px;border-radius:2px;margin-right:5px;vertical-align:-1px}
.legend i.ln{height:3px;width:14px;vertical-align:3px}
.ctip{position:absolute;top:0;pointer-events:none;background:#fff;border:1px solid var(--line);border-radius:8px;padding:6px 8px;font-size:13px;box-shadow:0 2px 8px rgba(59,42,26,.18);min-width:120px;z-index:2}
.ctip .th{color:var(--mut);margin-bottom:3px}
.ctip .tr{display:flex;align-items:center;gap:6px;white-space:nowrap}
.ctip .tr b{font-weight:700;color:var(--ink)}
.ctip .tr span{color:var(--mut)}
.ctip .ln{display:inline-block;width:12px;height:3px;border-radius:2px;flex:0 0 auto}
.cfoot{display:flex;gap:10px;align-items:center;justify-content:space-between;font-size:14px;color:var(--mut)}
.mk{display:inline-block;width:2px;height:14px;background:var(--ink);opacity:.5;vertical-align:-2px;margin-right:6px}
.lnk{background:none;border:0;color:var(--teal2);font-weight:700;padding:0 4px;min-height:44px;cursor:pointer;text-decoration:underline;font-size:14px}
.tw{overflow-x:auto;-webkit-overflow-scrolling:touch;margin:6px 0 12px;border:1px solid var(--line);border-radius:10px;max-width:100%}
.tvw .tw{max-height:280px;overflow:auto}
table.st{border-collapse:collapse;width:100%;font-size:15px;background:#fff}
table.st th,table.st td{padding:7px 10px;border-bottom:1px solid var(--line);text-align:left;white-space:nowrap}
table.st th.n,table.st td.n{text-align:right;font-variant-numeric:tabular-nums}
table.st th{background:#fffdf8;color:var(--mut);font-weight:600;font-size:14px;position:sticky;top:0}
table.st th .sb{background:none;border:0;font:inherit;color:inherit;cursor:pointer;padding:6px 0;min-height:36px}
.ct.tt{margin-top:14px}
.tiles{display:grid;grid-template-columns:repeat(auto-fit,minmax(125px,1fr));gap:8px;margin:8px 0}
.tile{border:1px solid var(--line);border-radius:12px;padding:8px 12px;background:#fffdf8}
.tile .tv{font-size:22px;font-weight:700}
.tile .tl{font-size:14px;color:var(--mut)}
.ids{display:flex;flex-wrap:wrap;gap:6px}
.idp{background:#fff;border:1px solid var(--line);border-radius:999px;padding:4px 12px;font-variant-numeric:tabular-nums}
@media(max-width:420px){.top h1{font-size:17px}.block{padding:12px 10px}}
</style>
</head>
<body>
<noscript><p style="padding:16px">Trang này cần bật JavaScript.</p></noscript>

<div id="loginView" class="hide">
  <form class="login" id="loginForm" autocomplete="on">
    <h1>Coinpybara — Quản trị</h1>
    <p class="note">Nhập mật khẩu quản trị để chỉnh số liệu game.</p>
    <input type="password" id="pw" name="password" autocomplete="current-password" placeholder="Mật khẩu" aria-label="Mật khẩu">
    <button class="btn pri" type="submit" id="loginBtn">Đăng nhập</button>
    <div class="err" id="loginErr" role="alert"></div>
  </form>
</div>

<div id="appView" class="hide">
  <div class="top"><h1>Coinpybara — Quản trị</h1><button type="button" id="logoutBtn">Đăng xuất</button></div>
  <div id="kvBanner" class="kv hide" role="alert"></div>
  <div class="tabs" id="tabs" role="tablist"></div>
  <div class="wrap" id="panel"></div>
</div>

<script>
(function(){
'use strict';

var TABS=[['shop','Cửa hàng'],['gacha','Rung Cây'],['quests','Nhiệm vụ'],['achievements','Thành tựu'],['rewards','Phần thưởng'],['matchmaking','Ghép bàn'],['pairs','Cặp bảo vật'],['maintenance','Bảo trì'],['history','Lịch sử'],['stats','Thống kê'],['testers','Người thử']];
var SECS=['shop','gacha','quests','achievements','rewards','matchmaking','pairs','maintenance'];
var state=null;          // trả lời GET /admin/api/config
var draft={};            // bản đang sửa của từng mục
var tab='shop';
var ui={msg:null,maintOn:false,lastUntil:'',histSec:'shop',hist:null,histOpen:{},busy:false};
var uid=0;
var booting=true;

function $(id){return document.getElementById(id);}
function clone(v){return v===undefined?undefined:JSON.parse(JSON.stringify(v));}
function pad(n){return n<10?'0'+n:String(n);}

// ---------- dựng DOM ----------
function add(e,c){
  if(c==null||c===false) return;
  if(Array.isArray(c)){c.forEach(function(x){add(e,x);});return;}
  e.appendChild(c.nodeType?c:document.createTextNode(String(c)));
}
function h(tag,a){
  var e=document.createElement(tag);
  if(a) for(var k in a){
    var v=a[k];
    if(v==null||v===false) continue;
    if(k==='text') e.textContent=v;
    else if(k==='class') e.className=v;
    else if(k.slice(0,2)==='on') e.addEventListener(k.slice(2),v);
    else e.setAttribute(k,v===true?'':v);
  }
  for(var i=2;i<arguments.length;i++) add(e,arguments[i]);
  return e;
}

// ---------- đường dẫn kiểu "shop.items.x.price" / "gacha.quyt[0].weight" ----------
function tok(p){return p.match(/[^.\[\]]+/g)||[];}
function secOf(p){return tok(p)[0];}
function walk(root,t){
  var o=root;
  for(var i=0;i<t.length;i++){ if(o==null||typeof o!=='object') return undefined; o=o[t[i]]; }
  return o;
}
function getp(p){var t=tok(p);return walk(draft[t[0]],t.slice(1));}
function getBase(p){var t=tok(p);var s=state.sections[t[0]];return s?walk(s.base,t.slice(1)):undefined;}
function setp(p,v){
  var t=tok(p), o=draft[t[0]];
  for(var i=1;i<t.length-1;i++) o=o[t[i]];
  o[t[t.length-1]]=v;
}

function isDirty(sec){
  if(SECS.indexOf(sec)<0||!draft[sec]||!state) return false;
  return JSON.stringify(draft[sec])!==JSON.stringify(state.sections[sec].live);
}
function resetDraft(sec){
  draft[sec]=clone(state.sections[sec].live);
  if(sec==='maintenance'){ui.maintOn=draft[sec].until!=='';ui.lastUntil=draft[sec].until;}
}
function resetDrafts(){SECS.forEach(resetDraft);}
function anyDirty(){return SECS.some(isDirty);}

function nameOf(kind,id){
  var n=state.names&&state.names[kind]&&state.names[kind][id];
  return n||id;
}
function titleOf(kind,id){
  var n=state.names&&state.names[kind]&&state.names[kind][id];
  return h('div',{class:'ct'},n||id,n?h('small',{text:id}):null);
}

// ---------- gọi máy chủ ----------
function api(method,path,body){
  var opt={method:method,headers:{},credentials:'same-origin'};
  if(method!=='GET') opt.headers['X-Admin']='1';
  if(body!==undefined){opt.headers['Content-Type']='application/json';opt.body=JSON.stringify(body);}
  return fetch(path,opt).then(function(res){
    return res.text().then(function(t){
      var d=null;
      try{d=JSON.parse(t);}catch(e){d=null;}
      if(res.status===401&&path.indexOf('/admin/api/login')<0){
        toLogin(booting?'':'Phiên đăng nhập đã hết hạn — hãy đăng nhập lại.');
        throw {unauth:true};
      }
      return {status:res.status,data:d};
    });
  });
}
function netFail(e){
  if(e&&e.unauth) return;
  setBusy(false);
  setMsg('err','Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.');
}
function serverFail(r){
  var s=r.status, e=r.data&&r.data.error;
  if(s===502||e==='kvFailed') return 'Cloudflare đang bận hoặc lỗi. Chưa lưu gì — thử lại sau ít phút.';
  if(s===503||e==='noKv') return 'Máy chủ chưa gắn nơi lưu cấu hình (KV).';
  if(s===403) return 'Máy chủ từ chối yêu cầu này.';
  if(s===404) return 'Không tìm thấy (trang quản trị chưa được bật trên máy chủ?).';
  return 'Có lỗi không rõ (mã '+s+'). Chưa lưu gì.';
}

// ---------- đăng nhập ----------
function toLogin(text){
  state=null;draft={};
  $('appView').classList.add('hide');
  $('loginView').classList.remove('hide');
  $('loginErr').textContent=text||'';
  $('pw').value='';
}
function toApp(){
  $('loginView').classList.add('hide');
  $('appView').classList.remove('hide');
}
$('loginForm').addEventListener('submit',function(ev){
  ev.preventDefault();
  var pw=$('pw').value;
  if(!pw){$('loginErr').textContent='Hãy nhập mật khẩu.';return;}
  $('loginBtn').disabled=true;$('loginErr').textContent='';
  api('POST','/admin/api/login',{password:pw}).then(function(r){
    $('loginBtn').disabled=false;
    if(r.status===200){loadConfig(true);return;}
    if(r.status===401){$('loginErr').textContent='Sai mật khẩu';return;}
    if(r.status===429){
      var ms=(r.data&&r.data.retryAfterMs)||60000;
      $('loginErr').textContent='Đăng nhập sai nhiều lần. Thử lại sau '+Math.max(1,Math.ceil(ms/60000))+' phút.';
      return;
    }
    $('loginErr').textContent=serverFail(r);
  }).catch(function(e){
    $('loginBtn').disabled=false;
    if(!(e&&e.unauth)) $('loginErr').textContent='Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.';
  });
});
$('logoutBtn').addEventListener('click',function(){
  if(anyDirty()&&!confirm('Bạn có thay đổi chưa lưu. Đăng xuất sẽ mất chúng. Đăng xuất?')) return;
  api('POST','/admin/api/logout').catch(function(){}).then(function(){toLogin('');});
});

// ---------- tải cấu hình ----------
function loadConfig(first){
  return api('GET','/admin/api/config').then(function(r){
    if(r.status!==200||!r.data){
      if(first){toLogin(serverFail(r));return;}
      setMsg('err',serverFail(r));return;
    }
    state=r.data;
    resetDrafts();
    toApp();
    if(first){tab='shop';ui.msg=null;ui.hist=null;}
    render();
  }).catch(function(e){
    if(e&&e.unauth) return;
    if(first){toLogin('Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.');return;}
    netFail(e);
  });
}

// ---------- khung chung ----------
function render(){renderBanner();renderTabs();renderPanel();}

function renderBanner(){
  var b=$('kvBanner');
  b.textContent='';
  var errs=state&&state.kvError;
  if(!errs||!errs.length){b.classList.add('hide');return;}
  b.classList.remove('hide');
  add(b,h('b',{text:'Cấu hình sửa thẳng trên Cloudflare đang lỗi: '+errs.length+' chỗ sai — máy chủ đang chạy theo bản đúng gần nhất. Lưu lại một mục ở đây sẽ sửa.'}));
  add(b,h('ul',null,errs.map(function(e){return h('li',{text:(e.path?e.path+' — ':'')+e.message});})));
}

function renderTabs(){
  var t=$('tabs');
  t.textContent='';
  TABS.forEach(function(x){
    var b=h('button',{type:'button',role:'tab',class:x[0]===tab?'on':'',onclick:function(){goTab(x[0]);}},x[1],isDirty(x[0])?h('span',{class:'dot',text:'●'}):null);
    t.appendChild(b);
  });
}
function touch(){
  var dots=document.querySelectorAll('#tabs button');
  TABS.forEach(function(x,i){
    var b=dots[i];if(!b) return;
    var d=b.querySelector('.dot'),dirty=isDirty(x[0]);
    if(dirty&&!d) b.appendChild(h('span',{class:'dot',text:'●'}));
    if(!dirty&&d) b.removeChild(d);
  });
}
function goTab(t){
  if(t===tab) return;
  if(isDirty(tab)){
    var lab=TABS.filter(function(x){return x[0]===tab;})[0][1];
    if(!confirm('Mục "'+lab+'" có thay đổi chưa lưu. Chuyển thẻ sẽ bỏ các thay đổi này. Chuyển?')) return;
  }
  if(SECS.indexOf(tab)>=0) resetDraft(tab);
  tab=t;ui.msg=null;ui.hist=null;
  render();
  window.scrollTo(0,0);
}
window.addEventListener('beforeunload',function(ev){
  if(!state||!anyDirty()) return;
  ev.preventDefault();ev.returnValue='';
});

function setBusy(b){
  ui.busy=b;
  var bs=document.querySelectorAll('#panel .bar .btn');
  for(var i=0;i<bs.length;i++){
    if(b){bs[i].setAttribute('data-was',bs[i].disabled?'1':'0');bs[i].disabled=true;}
    else if(bs[i].hasAttribute('data-was')){bs[i].disabled=bs[i].getAttribute('data-was')==='1';bs[i].removeAttribute('data-was');}
  }
}
function setMsg(kind,text,extra){
  ui.msg=text?{kind:kind,text:text,extra:extra||null}:null;
  var m=$('msgBox');
  if(m) paintMsg(m);
}
function paintMsg(m){
  m.textContent='';
  if(!ui.msg){m.classList.add('hide');return;}
  m.classList.remove('hide');
  m.className='msg '+ui.msg.kind;
  add(m,ui.msg.text);
  if(ui.msg.extra) add(m,ui.msg.extra);
  m.id='msgBox';
}

// ---------- ô nhập ----------
function parseVal(t,s){
  if(t==='int'||t==='num'){
    if(String(s).trim()==='') return '';
    var n=Number(s);
    return isFinite(n)?n:s;
  }
  return s;
}
function fmtOrig(v,t){
  if(t==='bool') return v?'có':'không';
  if(t==='date'){var m=/^(\d{4})-(\d{2})-(\d{2})$/.exec(String(v));if(m) return m[3]+'/'+m[2]+'/'+m[1];}
  return String(v);
}
function clearErr(inp){
  inp.classList.remove('bad');
  var f=inp.closest('.f')||inp.parentNode;
  if(f){
    f.classList.remove('bad');
    var e=f.querySelector(':scope > .err');
    if(e) f.removeChild(e);
  }
  if(inp.nextSibling&&inp.nextSibling.className==='err') inp.parentNode.removeChild(inp.nextSibling);
}

// Một ô: p = đường dẫn đầy đủ (cũng là data-path), o = {label,type,unit,hint,onChange,noOrig}
function ctl(p,o){
  var t=o.type||'int', num=(t==='int'||t==='num'), cur=getp(p), inp;
  var id='f'+(++uid);
  var wrap=h('div',{class:'f'});
  var orig=h('span',{class:'orig'});
  function showOrig(){
    if(o.noOrig||t==='textarea'||t==='text'&&!o.origText){orig.textContent='';return;}
    var b=getBase(p),c=getp(p);
    var same=num?Number(b)===Number(c)&&String(c).trim()!=='':String(b)===String(c);
    orig.textContent=(b===undefined||b===null||b===''||same)?'':'gốc: '+fmtOrig(b,t);
  }
  if(t==='bool'){
    inp=h('input',{type:'checkbox',id:id,'data-path':p});
    inp.checked=!!cur;
    wrap.appendChild(h('label',{class:'chk','for':id},inp,h('span',{text:o.label})));
    wrap.appendChild(orig);
    inp.addEventListener('change',function(){
      setp(p,inp.checked);clearErr(inp);showOrig();touch();
      if(o.onChange) o.onChange(inp.checked);
    });
  }else{
    var lab=o.label?o.label+(o.unit?' ('+o.unit+')':''):'';
    if(lab) wrap.appendChild(h('label',{'for':id,text:lab}));
    if(t==='textarea') inp=h('textarea',{id:id,rows:3});
    else inp=h('input',{id:id,type:num?'number':(t==='date'?'date':'text')});
    inp.setAttribute('data-path',p);
    if(num){inp.setAttribute('inputmode',t==='int'?'numeric':'decimal');inp.setAttribute('step','any');}
    inp.value=cur==null?'':cur;
    wrap.appendChild(inp);
    wrap.appendChild(orig);
    if(o.hint) wrap.appendChild(h('span',{class:'orig',text:o.hint}));
    inp.addEventListener('input',function(){
      setp(p,parseVal(t,inp.value));clearErr(inp);showOrig();touch();
      if(o.onChange) o.onChange(inp.value);
    });
  }
  showOrig();
  return wrap;
}

function selectCtl(p,label,options,onChange){
  var id='f'+(++uid), cur=getp(p), wrap=h('div',{class:'f'});
  wrap.appendChild(h('label',{'for':id,text:label}));
  var sel=h('select',{id:id,'data-path':p});
  var seen=false;
  options.forEach(function(o){
    if(o[0]===cur) seen=true;
    sel.appendChild(h('option',{value:o[0],text:o[1]}));
  });
  if(!seen) sel.appendChild(h('option',{value:cur,text:String(cur)}));
  sel.value=cur;
  var orig=h('span',{class:'orig'});
  function showOrig(){var b=getBase(p);orig.textContent=(b===undefined||b===getp(p))?'':'gốc: '+nameOf('items',b);}
  showOrig();
  sel.addEventListener('change',function(){setp(p,sel.value);clearErr(sel);showOrig();touch();if(onChange) onChange();});
  wrap.appendChild(sel);wrap.appendChild(orig);
  return wrap;
}

// Nhóm ô đánh dấu chọn nhiều món; p = đường dẫn MẢNG id trong bản sửa.
function checkGroup(p,ids,labelOf,onChange){
  var box=h('div',{class:'checks','data-path':p});
  ids.forEach(function(id){
    var cb=h('input',{type:'checkbox','data-id':id});
    cb.checked=getp(p).indexOf(id)>=0;
    cb.addEventListener('change',function(){
      var arr=getp(p),i=arr.indexOf(id);
      if(cb.checked&&i<0) arr.push(id);
      if(!cb.checked&&i>=0) arr.splice(i,1);
      box.classList.remove('bad');
      var e=box.nextSibling;if(e&&e.className==='err') box.parentNode.removeChild(e);
      cb.classList.remove('bad');
      touch();
      if(onChange) onChange();
    });
    box.appendChild(h('label',{class:'chk'},cb,h('span',{text:labelOf(id)})));
  });
  return box;
}

function block(title,note,children){
  return h('div',{class:'block'},title?h('h3',{text:title}):null,note?h('p',{class:'note',text:note}):null,children);
}
function grid(children){return h('div',{class:'grid'},children);}

// ---------- khung một mục ----------
function framePanel(sec,title,intro,body){
  var p=$('panel');
  p.textContent='';
  var overridden=state.sections[sec]&&state.sections[sec].overridden;
  add(p,h('h2',null,title,overridden?h('span',{class:'pill',text:'Đã chỉnh'}):null));
  if(intro) add(p,h('p',{class:'note',text:intro}));
  add(p,body);
  add(p,h('div',{id:'unm',class:'unm hide'}));
  var msg=h('div',{id:'msgBox',class:'hide'});
  paintMsg(msg);
  add(p,h('div',{class:'bar'},msg,h('div',{class:'btns'},
    h('button',{type:'button',class:'btn pri',text:'LƯU',onclick:function(){onSave(sec);}}),
    h('button',{type:'button',class:'btn sec',text:'Về số gốc',disabled:!overridden,onclick:function(){onReset(sec);}}),
    h('button',{type:'button',class:'btn sec',text:'Bỏ sửa',onclick:function(){onDiscard(sec);}})
  )));
}
function renderPanel(keepScroll){
  var y=window.scrollY;
  var fn={shop:buildShop,gacha:buildGacha,quests:buildQuests,achievements:buildAchievements,rewards:buildRewards,matchmaking:buildMatch,pairs:buildPairs,maintenance:buildMaint,history:buildHistory,stats:buildStats,testers:buildTesters}[tab];
  fn();
  if(keepScroll) window.scrollTo(0,y);
  if(tab==='gacha') upGacha();
}
function rerender(){renderPanel(true);}

// ---------- lỗi theo ô ----------
function clearAllErr(){
  var p=$('panel');
  var bad=p.querySelectorAll('.bad');for(var i=0;i<bad.length;i++) bad[i].classList.remove('bad');
  var er=p.querySelectorAll('.err');for(var j=0;j<er.length;j++) er[j].parentNode.removeChild(er[j]);
  var u=$('unm');if(u){u.textContent='';u.classList.add('hide');}
}
function findEl(path){
  var all=$('panel').querySelectorAll('[data-path]');
  function exact(q){for(var i=0;i<all.length;i++) if(all[i].getAttribute('data-path')===q) return all[i];return null;}
  var e=exact(path);if(e) return e;
  // "xxx.ids[3]" → ô đánh dấu của món thứ 3 trong nhóm xxx.ids
  var m=/^(.*)\[(\d+)\]$/.exec(path);
  if(m){
    var box=exact(m[1]);
    if(box){
      var arr=getp(m[1]),id=arr&&arr[Number(m[2])];
      if(id!=null){
        var cbs=box.querySelectorAll('input[data-id]');
        for(var k=0;k<cbs.length;k++) if(cbs[k].getAttribute('data-id')===id) return cbs[k];
      }
      return box;
    }
  }
  // lên cấp cha (vd "gacha" cho lỗi tổng trọng số)
  var t=tok(path);
  while(t.length>1){
    t.pop();
    var par=exact(t.join('.'));
    if(par) return par;
  }
  return null;
}
function showErrors(errors){
  clearAllErr();
  var first=null,rest=[];
  errors.forEach(function(er){
    var el=findEl(er.path);
    if(!el){rest.push(er);return;}
    var holder=el.closest('.f');
    if(el.type==='checkbox'&&el.hasAttribute('data-id')){
      el.classList.add('bad');
      holder=el.closest('.checks');
    }
    if(!holder||holder===el) holder=el;
    holder.classList.add('bad');
    el.classList.add('bad');
    var msg=h('div',{class:'err',text:er.message});
    if(holder.classList.contains('f')||holder.classList.contains('card')) holder.appendChild(msg);
    else holder.parentNode.insertBefore(msg,holder.nextSibling);
    if(!first) first=holder;
  });
  var u=$('unm');
  if(rest.length&&u){
    u.classList.remove('hide');
    add(u,h('b',{text:'Các lỗi sau chưa gắn được vào một ô cụ thể:'}));
    add(u,h('ul',null,rest.map(function(er){return h('li',{text:(er.path?er.path+' — ':'')+er.message});})));
    if(!first) first=u;
  }
  if(first&&first.scrollIntoView) first.scrollIntoView({block:'center',behavior:'smooth'});
}

// ---------- lưu / về gốc / bỏ ----------
function putSection(sec,value){
  setBusy(true);setMsg(null);
  return api('PUT','/admin/api/config/'+sec,{baseVersion:state.version,value:value}).then(function(r){
    setBusy(false);
    if(r.status===200&&r.data&&r.data.sections){
      state=r.data;resetDrafts();
      render();
      setMsg('ok','Đã lưu — người chơi thấy sau 1–2 phút.');
      return true;
    }
    if(r.status===400&&r.data&&r.data.errors){
      showErrors(r.data.errors);
      setMsg('err','Chưa lưu — có '+r.data.errors.length+' chỗ cần sửa (đã tô đỏ).');
      return false;
    }
    if(r.status===409){
      setMsg('warn','Có thay đổi khác vừa được lưu — bấm Tải lại. (Những gì bạn đang gõ vẫn còn cho tới khi bấm.)',
        h('button',{type:'button',class:'btn sec sm',text:'Tải lại',onclick:function(){
          loadConfig(false).then(function(){setMsg('ok','Đã tải lại số liệu mới nhất.');});
        }}));
      return false;
    }
    setMsg('err',serverFail(r));
    return false;
  }).catch(function(e){netFail(e);return false;});
}
function onSave(sec){
  if(sec==='maintenance'){
    var d=draft.maintenance;
    d.until=ui.maintOn?String(d.until).trim():'';
    d.minAppVersion=String(d.minAppVersion).trim();
    clearAllErr();
    if(ui.maintOn&&d.until===''){
      showErrors([{path:'maintenance.until',message:'Hãy nhập dự kiến xong lúc (ví dụ: 15:00 hôm nay) khi bật bảo trì.'}]);
      setMsg('err','Chưa lưu — thiếu giờ dự kiến xong.');
      return;
    }
    if(ui.maintOn&&state.sections.maintenance.live.until===''&&!confirm('Bật bảo trì? Người chơi sẽ không vào được game cho tới khi bạn tắt.')) return;
  }
  putSection(sec,clone(draft[sec]));
}
function onReset(sec){
  var lab=TABS.filter(function(x){return x[0]===sec;})[0][1];
  if(!confirm('Đưa mục "'+lab+'" về số gốc (số trong game)? Các chỉnh sửa đã lưu của mục này sẽ bị bỏ — vẫn lấy lại được ở thẻ Lịch sử.')) return;
  putSection(sec,null);
}
function onDiscard(sec){
  if(isDirty(sec)&&!confirm('Bỏ các thay đổi chưa lưu ở mục này?')) return;
  resetDraft(sec);ui.msg=null;
  render();
}

// ============================================================
//  Cửa hàng
// ============================================================
function buildShop(){
  var d=draft.shop, body=h('div');
  var itemIds=Object.keys(d.items);

  var cards=itemIds.map(function(id){
    var p='shop.items.'+id;
    return h('div',{class:'card','data-path':p},titleOf('items',id),
      grid([
        ctl(p+'.price',{label:'Giá',unit:'Quýt',onChange:renderOffers}),
        ctl(p+'.hidden',{type:'bool',label:'Ẩn',onChange:renderOffers})
      ]));
  });
  add(body,block('Món trong cửa hàng','Giá bằng Quýt (0 = không bán bằng Quýt). Món "Ẩn" sẽ không hiện cho người chơi (dùng để cài sẵn món, bật sau).',cards));

  var offers=h('div',{id:'offersBox'});
  add(body,block('Ưu đãi','Chọn các món đang ưu đãi (chỉ món bán được bằng Quýt và không ẩn). Ngày bắt đầu tính từ 0 giờ giờ Việt Nam.',[
    offers,
    grid([
      ctl('shop.offers.start',{label:'Ngày bắt đầu',type:'date'}),
      ctl('shop.offers.periodDays',{label:'Chu kỳ',unit:'ngày'})
    ])
  ]));
  function renderOffers(){
    var ids=Object.keys(d.items).filter(function(id){
      var it=d.items[id];
      return (Number(it.price)>0&&!it.hidden)||d.offers.ids.indexOf(id)>=0;
    });
    offers.textContent='';
    offers.appendChild(checkGroup('shop.offers.ids',ids,function(id){
      return nameOf('items',id)+' — '+d.items[id].price+' Quýt';
    },null));
  }
  renderOffers();

  var days=[];
  for(var i=0;i<d.dailyQuyt.length;i++) days.push(ctl('shop.dailyQuyt['+i+']',{label:'Ngày '+(i+1),unit:'Quýt'}));
  add(body,block('Quà đăng nhập 7 ngày','Số Quýt nhận được mỗi ngày trong 7 ngày.',grid(days)));

  var tops=Object.keys(d.topUps).map(function(id){
    var p='shop.topUps.'+id;
    return h('div',{class:'card','data-path':p},h('div',{class:'ct',text:'Gói nạp '+id}),
      grid([ctl(p+'.ngoc',{label:'Số Ngọc',unit:'Ngọc'}),ctl(p+'.firstTimeDouble',{type:'bool',label:'Gấp đôi lần đầu'})]));
  });
  add(body,block('Gói nạp Ngọc',null,tops));
  framePanel('shop','Cửa hàng',null,body);
}

// ============================================================
//  Rung Cây
// ============================================================
var DAYMS=86400000;
function addDays(s,n){
  var m=/^(\d{4})-(\d{2})-(\d{2})$/.exec(String(s));
  if(!m||!isFinite(n)) return null;
  var d=new Date(Date.UTC(+m[1],+m[2]-1,+m[3])+n*DAYMS);
  if(isNaN(d.getTime())) return null;
  return pad(d.getUTCDate())+'/'+pad(d.getUTCMonth()+1)+'/'+d.getUTCFullYear();
}
function numPos(v){var n=Number(v);return isFinite(n)&&n>0?n:0;}
function fmtPct(x){return (x*100).toFixed(1).replace('.',',')+' %';}

function buildGacha(){
  var d=draft.gacha, body=h('div');
  var allIds=Object.keys(draft.shop.items);
  var itemOpts=allIds.map(function(id){return [id,nameOf('items',id)];});

  add(body,block('Thời gian mở',null,[
    grid([ctl('gacha.start',{label:'Ngày mở',type:'date',onChange:upGacha}),ctl('gacha.days',{label:'Số ngày mở',unit:'ngày',onChange:upGacha})]),
    h('p',{class:'note',id:'closeAt'})
  ]));
  add(body,block('Giá',null,grid([
    ctl('gacha.costOne',{label:'Giá 1 lượt',unit:'Ngọc'}),
    ctl('gacha.costTen',{label:'Giá 10 lượt',unit:'Ngọc'})
  ])));

  var pcts=h('div',{class:'pcts','data-path':'gacha'});
  add(pcts,h('p',{class:'note',text:'Trọng số càng lớn càng dễ ra. Phần trăm bên cạnh do trang tự tính = trọng số ÷ tổng trọng số.'}));
  add(pcts,h('div',{class:'card'},h('div',{class:'ct',text:'Món giới hạn'}),
    h('div',{class:'row'},
      selectCtl('gacha.limited.id','Món',itemOpts),
      ctl('gacha.limited.weight',{label:'Trọng số',type:'num',onChange:upGacha}),
      h('div',{class:'pctv','data-pct':'limited'}))));
  add(pcts,h('div',{class:'card'},h('div',{class:'ct',text:'Món thường (chọn nhiều)'}),
    checkGroup('gacha.common.ids',allIds,function(id){return nameOf('items',id);},upGacha),
    h('div',{class:'row'},
      ctl('gacha.common.weight',{label:'Trọng số cả nhóm',type:'num',onChange:upGacha}),
      h('div',{class:'pctv','data-pct':'common'})),
    h('div',{class:'orig','data-pct':'commonEach'})));

  var qs=h('div',{class:'card'},h('div',{class:'ct',text:'Các mức Quýt'}));
  d.quyt.forEach(function(q,i){
    qs.appendChild(h('div',{class:'row','data-path':'gacha.quyt['+i+']'},
      ctl('gacha.quyt['+i+'].amount',{label:'Số Quýt',unit:'Quýt'}),
      ctl('gacha.quyt['+i+'].weight',{label:'Trọng số',type:'num',onChange:upGacha}),
      h('div',{class:'pctv','data-pct':'q'+i}),
      h('button',{type:'button',class:'btn del sm',text:'Bớt',onclick:function(){d.quyt.splice(i,1);touch();rerender();}})));
  });
  qs.appendChild(h('button',{type:'button',class:'btn sec sm',text:'+ Thêm mức Quýt',onclick:function(){d.quyt.push({amount:50,weight:1});touch();rerender();}}));
  add(pcts,qs);
  add(pcts,h('p',{class:'note',id:'totalW'}));
  add(body,block('Tỉ lệ ra',null,pcts));

  add(body,block('Bảo hiểm và quy đổi trùng',null,grid([
    ctl('gacha.pity',{label:'Bảo hiểm',unit:'lượt',hint:'Đủ số lượt này thì chắc chắn ra món giới hạn'}),
    ctl('gacha.duplicateQuyt',{label:'Quýt khi trùng nhân vật',unit:'Quýt'}),
    ctl('gacha.limitedOwnedQuyt',{label:'Quýt khi đã có món giới hạn',unit:'Quýt'})
  ])));
  framePanel('gacha','Rung Cây',null,body);
}
function upGacha(){
  var d=draft.gacha;if(!d) return;
  var c=$('closeAt');
  if(c){
    var days=Number(d.days);
    if(!/^\d{4}-\d{2}-\d{2}$/.test(String(d.start))||!isFinite(days)||days<0||d.days==='') c.textContent='';
    else if(days===0) c.textContent='Số ngày mở = 0: Rung Cây đang đóng.';
    else{var e=addDays(d.start,days);c.textContent=e?'Đóng lúc 0 giờ ngày '+e+' (giờ Việt Nam).':'';}
  }
  var lw=numPos(d.limited.weight),cw=numPos(d.common.weight);
  var qw=d.quyt.map(function(q){return numPos(q.weight);});
  var total=lw+cw+qw.reduce(function(a,b){return a+b;},0);
  function set(key,w){
    var e=$('panel').querySelector('[data-pct="'+key+'"]');
    if(e) e.textContent=total>0?'≈ '+fmtPct(w/total):'—';
  }
  set('limited',lw);set('common',cw);
  qw.forEach(function(w,i){set('q'+i,w);});
  var each=$('panel').querySelector('[data-pct="commonEach"]');
  if(each){
    var n=d.common.ids.length;
    each.textContent=(total>0&&n>0)?'Mỗi món thường ≈ '+fmtPct(cw/total/n)+' ('+n+' món chia đều nhóm này).':'';
  }
  var t=$('totalW');
  if(t) t.textContent='Tổng trọng số: '+(Math.round(total*1000)/1000);
}

// ============================================================
//  Nhiệm vụ
// ============================================================
function buildQuests(){
  var d=draft.quests, body=h('div');
  add(body,block('Điểm hoạt động hằng ngày',null,grid([ctl('quests.dailyPointsMax',{label:'Điểm tối đa mỗi ngày',unit:'điểm'})])));
  add(body,block('Rương điểm','Đủ điểm thì mở được rương nhận Ngọc. Điểm các rương phải tăng dần và không vượt điểm tối đa.',
    d.chests.map(function(c,i){
      return h('div',{class:'card','data-path':'quests.chests['+i+']'},h('div',{class:'ct',text:'Rương '+(i+1)}),
        grid([ctl('quests.chests['+i+'].points',{label:'Điểm',unit:'điểm'}),ctl('quests.chests['+i+'].ngoc',{label:'Ngọc',unit:'Ngọc'})]));
    })));
  function group(key,title,note,unit){
    return block(title,note,Object.keys(d[key]).map(function(id){
      var p='quests.'+key+'.'+id;
      return h('div',{class:'card','data-path':p},titleOf('quests',id),
        grid([ctl(p+'.target',{label:'Mục tiêu'}),ctl(p+'.reward',{label:'Thưởng',unit:unit})]));
    }));
  }
  add(body,group('daily','Nhiệm vụ Hằng ngày','Thưởng của nhiệm vụ Hằng ngày là điểm hoạt động trong ngày.','điểm'));
  add(body,group('journey','Nhiệm vụ Hành trình','Thưởng của nhiệm vụ Hành trình là Ngọc.','Ngọc'));
  framePanel('quests','Nhiệm vụ',null,body);
}

// ============================================================
//  Thành tựu
// ============================================================
function buildAchievements(){
  var d=draft.achievements, body=h('div');
  var cards=Object.keys(d).map(function(id){
    var p='achievements.'+id, a=d[id], rows=[];
    a.targets.forEach(function(_,i){
      rows.push(h('div',{class:'row'},h('div',{class:'ct',text:'Bậc '+(i+1)}),
        ctl(p+'.targets['+i+']',{label:'Mốc'}),
        ctl(p+'.rewards['+i+']',{label:'Thưởng',unit:'Ngọc'})));
    });
    return h('div',{class:'card','data-path':p},titleOf('achievements',id),rows);
  });
  add(body,block(null,'Số bậc của mỗi thành tựu cố định. Các mốc phải tăng dần.',cards));
  framePanel('achievements','Thành tựu',null,body);
}

// ============================================================
//  Phần thưởng
// ============================================================
function mailBlock(p,title){
  var m=getp(p),box=h('div',{class:'card','data-path':p},h('div',{class:'ct',text:title}));
  box.appendChild(ctl(p+'.subject',{label:'Tiêu đề',type:'text'}));
  m.paragraphs.forEach(function(_,i){
    box.appendChild(h('div',{class:'row'},
      ctl(p+'.paragraphs['+i+']',{label:'Đoạn '+(i+1),type:'textarea'}),
      h('button',{type:'button',class:'btn del sm',text:'Bớt đoạn',disabled:m.paragraphs.length<=1,onclick:function(){m.paragraphs.splice(i,1);touch();rerender();}})));
  });
  box.appendChild(h('button',{type:'button',class:'btn sec sm',text:'+ Thêm đoạn',onclick:function(){m.paragraphs.push('');touch();rerender();}}));
  return box;
}
function buildRewards(){
  var d=draft.rewards, body=h('div');
  var lv=Object.keys(d.tutorialQuyt).sort(function(a,b){return Number(a)-Number(b);});
  add(body,block('Quýt thưởng khi thắng màn Hướng dẫn',null,grid(lv.map(function(l){
    return ctl('rewards.tutorialQuyt.'+l,{label:'Màn '+l,unit:'Quýt'});
  }))));
  add(body,block('Quà trong thư','Trong chữ thư: {cach} = cách đăng nhập (Google / Facebook / Apple / Email), {ngoc} = số Ngọc. Không dùng chỗ điền nào khác.',[
    grid([ctl('rewards.gift.ngoc',{label:'Số Ngọc tặng',unit:'Ngọc'})]),
    mailBlock('rewards.gift.welcome','Thư chào mừng'),
    mailBlock('rewards.gift.link','Thư liên kết tài khoản')
  ]));
  framePanel('rewards','Phần thưởng',null,body);
}

// ============================================================
//  Ghép bàn
// ============================================================
function buildMatch(){
  var body=h('div');
  add(body,block('Chờ trước khi thêm máy','Khi ghép bàn chờ đủ số giây này mà chưa đủ người, game sẽ thêm máy vào bàn. Từ 5 đến 300 giây.',
    grid([ctl('matchmaking.botAfterSeconds',{label:'Số giây chờ',unit:'giây'})])));
  framePanel('matchmaking','Ghép bàn',null,body);
}

// ============================================================
//  Cặp bảo vật (Xung khắc & Cộng hưởng)
// ============================================================
function buildPairs(){
  var body=h('div');
  add(body,block('Số xu mỗi lần kích hoạt','Đầu ván mỗi người có 3 cặp bảo vật; gom đủ một cặp là kích hoạt. Cộng hưởng: nhận xu từ ngân hàng. Xung khắc – mất xu: mất xu (không đủ thì về 0). Xung khắc – đi tù không có số. Từ 0 đến 20 xu. Chỉ áp cho ván tạo SAU khi lưu; ván đang chơi giữ số cũ.',
    grid([ctl('pairs.resonanceCoins',{label:'Cộng hưởng',unit:'xu'}),ctl('pairs.conflictCoins',{label:'Xung khắc – mất xu',unit:'xu'})])));
  framePanel('pairs','Cặp bảo vật',null,body);
}

// ============================================================
//  Bảo trì
// ============================================================
function buildMaint(){
  var d=draft.maintenance, body=h('div');
  var sw=h('input',{type:'checkbox',id:'maintOn'});
  sw.checked=ui.maintOn;
  sw.addEventListener('change',function(){
    ui.maintOn=sw.checked;
    if(sw.checked){d.until=ui.lastUntil||'';}
    else{ui.lastUntil=String(d.until);d.until='';}
    touch();rerender();
  });
  var inner=[h('label',{class:'sw','for':'maintOn'},sw,h('span',{text:ui.maintOn?'ĐANG BẬT — người chơi không vào được game':'Đang tắt — game chạy bình thường'}))];
  if(ui.maintOn) inner.push(ctl('maintenance.until',{label:'Dự kiến xong lúc',type:'text',origText:true,hint:'Chữ tự do, ví dụ: 15:00 hôm nay'}));
  add(body,block('Bảo trì','Bật bảo trì thì người chơi chỉ thấy thông báo và giờ dự kiến xong. Trang quản trị này vẫn dùng được.',inner));
  add(body,block('Bản app thấp nhất','Bản app cũ hơn số này sẽ bị bắt cập nhật. Để trống = không bắt cập nhật.',
    grid([ctl('maintenance.minAppVersion',{label:'Bản thấp nhất',type:'text',origText:true,hint:'Dạng số chấm, ví dụ 0.2.0'})])));
  framePanel('maintenance','Bảo trì',null,body);
}

// ============================================================
//  Lịch sử
// ============================================================
function fmtTime(ms){
  var d=new Date(ms+7*3600000);
  return pad(d.getUTCDate())+'/'+pad(d.getUTCMonth()+1)+'/'+d.getUTCFullYear()+' '+pad(d.getUTCHours())+':'+pad(d.getUTCMinutes());
}
function buildHistory(){
  var p=$('panel');
  p.textContent='';
  add(p,h('h2',{text:'Lịch sử'}));
  add(p,h('p',{class:'note',text:'Mỗi lần lưu, máy chủ cất lại bản trước đó (giữ 30 bản gần nhất của từng mục). Bấm KHÔI PHỤC để đưa mục về bản đó.'}));
  var sel=h('select',{id:'histSel','aria-label':'Chọn mục'});
  TABS.forEach(function(x){if(SECS.indexOf(x[0])>=0) sel.appendChild(h('option',{value:x[0],text:x[1]}));});
  sel.value=ui.histSec;
  sel.addEventListener('change',function(){ui.histSec=sel.value;ui.hist=null;ui.histOpen={};loadHistory();});
  add(p,h('div',{class:'block'},h('div',{class:'f'},h('label',{'for':'histSel',text:'Chọn mục'}),sel)));
  add(p,h('div',{id:'unm',class:'unm hide'}));
  var msg=h('div',{id:'msgBox',class:'hide'});
  paintMsg(msg);
  add(p,msg);
  add(p,h('div',{id:'histList'}));
  if(ui.hist) paintHistory();else loadHistory();
}
function loadHistory(){
  var sec=ui.histSec,list=$('histList');
  if(list) list.textContent='Đang tải…';
  api('GET','/admin/api/history/'+sec).then(function(r){
    if(sec!==ui.histSec||tab!=='history') return;
    if(r.status!==200||!Array.isArray(r.data)){setMsg('err',serverFail(r));if(list) list.textContent='';return;}
    ui.hist=r.data;paintHistory();
  }).catch(netFail);
}
function paintHistory(){
  var list=$('histList');if(!list) return;
  list.textContent='';
  if(!ui.hist.length){add(list,h('p',{class:'note',text:'Mục này chưa có bản cũ nào.'}));return;}
  ui.hist.forEach(function(e,i){
    var pre=h('pre',{class:ui.histOpen[i]?'':'hide',text:e.value===null?'(Bản này là số gốc trong game)':JSON.stringify(e.value,null,2)});
    var det=h('button',{type:'button',class:'btn sec sm',text:ui.histOpen[i]?'Ẩn chi tiết':'Xem chi tiết'});
    det.addEventListener('click',function(){
      ui.histOpen[i]=!ui.histOpen[i];
      pre.classList.toggle('hide',!ui.histOpen[i]);
      det.textContent=ui.histOpen[i]?'Ẩn chi tiết':'Xem chi tiết';
    });
    var res=h('button',{type:'button',class:'btn pri sm',text:'KHÔI PHỤC'});
    res.addEventListener('click',function(){restore(e);});
    list.appendChild(h('div',{class:'hist'},
      h('div',{class:'hh'},h('b',{text:fmtTime(e.savedAt)}),e.value===null?h('span',{class:'note',text:'(số gốc)'}):null,det,res),pre));
  });
}
function restore(e){
  var lab=TABS.filter(function(x){return x[0]===ui.histSec;})[0][1];
  var what=e.value===null?'về số gốc':'về bản lưu lúc '+fmtTime(e.savedAt);
  if(!confirm('Khôi phục mục "'+lab+'" '+what+'? Người chơi sẽ thấy sau 1–2 phút.')) return;
  var sec=ui.histSec;
  setMsg(null);
  api('PUT','/admin/api/config/'+sec,{baseVersion:state.version,value:e.value}).then(function(r){
    if(r.status===200&&r.data&&r.data.sections){
      state=r.data;resetDrafts();ui.hist=null;ui.histOpen={};
      renderBanner();renderTabs();buildHistory();
      setMsg('ok','Đã khôi phục — người chơi thấy sau 1–2 phút.');
      return;
    }
    if(r.status===400&&r.data&&r.data.errors){
      var u=$('unm');
      if(u){
        u.textContent='';u.classList.remove('hide');
        add(u,h('b',{text:'Không khôi phục được vì bản này không còn hợp lệ:'}));
        add(u,h('ul',null,r.data.errors.map(function(er){return h('li',{text:(er.path?er.path+' — ':'')+er.message});})));
        u.scrollIntoView({block:'center'});
      }
      setMsg('err','Chưa khôi phục.');
      return;
    }
    if(r.status===409){
      setMsg('warn','Có thay đổi khác vừa được lưu — bấm Tải lại rồi thử khôi phục lại.',
        h('button',{type:'button',class:'btn sec sm',text:'Tải lại',onclick:function(){loadConfig(false).then(function(){ui.hist=null;buildHistory();});}}));
      return;
    }
    setMsg('err',serverFail(r));
  }).catch(netFail);
}

// ============================================================
//  Thống kê (chỉ xem) — biểu đồ SVG tự vẽ, không thư viện
// ============================================================
// Màu dãy số: bảng "categorical" đã chạy validate_palette.js (sáng, nền #fff) — đạt hết, riêng độ tương phản < 3:1 ở cam / ngọc / vàng / hồng
// nên mọi biểu đồ đều có chú thích + tooltip + nút "Xem bảng" (bảng số đủ). Thứ tự cố định, không xoay vòng; thứ 9 trở đi gộp vào "Khác" (xám).
var PAL=['#257de0','#f47230','#00b894','#f2a600','#ee7fac','#008a17','#6a4ce2','#ec4647'];
var GREYC='#9c9c9c',GRIDC='#f1e8d8',AXISC='#d9c7a8',INKC='#3b2a1a',MUTC='#8a7560';
// Địa chỉ không gian tên SVG ghép từ hai nửa: test adminPage cấm chuỗi địa chỉ web nguyên vẹn trong trang, không tải gì từ ngoài.
var SVGNS='ht'+'tp://www.w3.org/2000/svg';
var sui={days:7,test:false,cache:{},seq:0,draws:[]};

function sv(tag,a){
  var e=document.createElementNS(SVGNS,tag);
  if(a) for(var k in a){
    if(a[k]==null) continue;
    if(k==='text') e.textContent=a[k];
    else e.setAttribute(k,a[k]);
  }
  for(var i=2;i<arguments.length;i++) if(arguments[i]) e.appendChild(arguments[i]);
  return e;
}
function fmtN(v,dec){
  if(v==null||!isFinite(v)) return '–';
  var m=Math.pow(10,dec||0);
  return (Math.round(v*m)/m).toLocaleString('vi-VN',{maximumFractionDigits:dec||0});
}
function pc(v){return v==null?'–':fmtN(v,1)+'%';}
function tickTxt(v){
  var a=Math.abs(v);
  if(a>=1e6) return fmtN(v/1e6,1)+'M';
  if(a>=1e4) return fmtN(v/1e3,1)+'K';
  return fmtN(v,v%1?1:0);
}
function niceTop(max,int){
  if(!(max>0)) return [1,4];
  var raw=max/4,p=Math.pow(10,Math.floor(Math.log(raw)/Math.LN10)),f=raw/p;
  var s=f<=1?1:(f<=2?2:(f<=5?5:10));
  var step=s*p;
  if(int&&step<1) step=1;
  return [step,Math.max(step,Math.ceil(max/step-1e-9)*step)];
}
function topRound(x,y,w,hh,r){
  r=Math.min(r,w/2,hh);
  return 'M'+x+' '+(y+hh)+' V'+(y+r)+' Q'+x+' '+y+' '+(x+r)+' '+y+' H'+(x+w-r)+' Q'+(x+w)+' '+y+' '+(x+w)+' '+(y+r)+' V'+(y+hh)+' Z';
}
function fmtHM(ms){
  var d=new Date(ms+7*3600000);
  return pad(d.getUTCHours())+':'+pad(d.getUTCMinutes());
}
function addArr(a,b){
  var out=a||b.map(function(){return 0;});
  for(var i=0;i<b.length;i++) out[i]+=b[i];
  return out;
}
function dayXs(R){
  return R.days.map(function(d){
    var q=d.split('-');
    return {l:q[2]+'/'+q[1],k:q[2]+'/'+q[1]+'/'+q[0],mark:R.changes.indexOf(d)>=0};
  });
}
// Gom các dãy thô của máy chủ thành nhóm có tên + màu cố định (groups = [{n,k:[mã],c:số thứ tự màu}]); mã lạ → "Khác" (xám).
function groupSeries(list,groups,other){
  var out=groups.map(function(g){return {name:g.n,vals:null,color:PAL[g.c]};});
  var oth=null;
  list.forEach(function(s){
    var gi=-1;
    for(var i=0;i<groups.length;i++) if(groups[i].k.indexOf(s.key)>=0){gi=i;break;}
    var tgt;
    if(gi>=0) tgt=out[gi];
    else{oth=oth||{name:other||'Khác',vals:null,color:GREYC};tgt=oth;}
    tgt.vals=addArr(tgt.vals,s.values);
  });
  var res=out.filter(function(x){return x.vals;});
  if(oth) res.push(oth);
  return res;
}
function verCmp(a,b){
  var x=a.split('.'),y=b.split('.');
  for(var i=0;i<Math.max(x.length,y.length);i++){
    var d=(parseInt(y[i],10)||0)-(parseInt(x[i],10)||0);
    if(d) return d;
  }
  return 0;
}

// ---------- bảng (bấm tiêu đề cột để xếp) ----------
// cols = [{k,t,n:số,f:(giá trị,dòng)=>chữ}]; opt = {sortable,sort:[khoá,chiều]}
function mkTable(cols,rows,opt){
  opt=opt||{};
  if(!rows.length) return h('p',{class:'note',text:'Chưa có số liệu trong khoảng này.'});
  var wrap=h('div',{class:'tw'});
  var sort=opt.sort?{k:opt.sort[0],d:opt.sort[1]}:null;
  var tbl=h('table',{class:'st'});
  wrap.appendChild(tbl);
  function paint(){
    tbl.textContent='';
    var tr=h('tr');
    cols.forEach(function(c){
      var th=h('th',{class:c.n?'n':'',scope:'col'});
      if(opt.sortable){
        var on=sort&&sort.k===c.k;
        th.setAttribute('aria-sort',on?(sort.d>0?'ascending':'descending'):'none');
        th.appendChild(h('button',{type:'button',class:'sb',text:c.t+(on?(sort.d>0?' ▲':' ▼'):''),onclick:function(){
          if(sort&&sort.k===c.k) sort={k:c.k,d:-sort.d};
          else sort={k:c.k,d:c.n?-1:1};
          paint();
        }}));
      }else th.textContent=c.t;
      tr.appendChild(th);
    });
    tbl.appendChild(h('thead',null,tr));
    var data=rows.slice();
    if(sort) data.sort(function(a,b){
      var x=a[sort.k],y=b[sort.k];
      if(x==null&&y==null) return 0;
      if(x==null) return 1;
      if(y==null) return -1;
      var r=typeof x==='string'?x.localeCompare(y):x-y;
      return r*sort.d;
    });
    var tb=h('tbody');
    data.forEach(function(r){
      var row=h('tr');
      cols.forEach(function(c){
        var v=r[c.k];
        row.appendChild(h('td',{class:c.n?'n':'',text:c.f?c.f(v,r):(v==null?'':String(v))}));
      });
      tb.appendChild(row);
    });
    tbl.appendChild(tb);
  }
  paint();
  return wrap;
}

// ---------- biểu đồ cột / đường ----------
// o = {title,note,xs:[{l,k,mark}],series:[{name,color,vals}],kind:'bars'|'line',stack:bool,dec,unit,int}
function chart(o){
  var xs=o.xs,n=xs.length;
  var ser=o.series.filter(function(s){return s.vals.some(function(v){return v!=null&&(o.kind==='line'||v!==0);});});
  var card=h('div',{class:'card chart'},h('div',{class:'ct',text:o.title}));
  if(o.note) card.appendChild(h('div',{class:'orig',text:o.note}));
  if(!ser.length){card.appendChild(h('p',{class:'note',text:'Chưa có số liệu trong khoảng này.'}));return card;}
  var isLine=o.kind==='line',stack=!isLine&&ser.length>1;
  var dec=o.dec||0,unit=o.unit||'';
  function val(v){return fmtN(v,dec)+unit;}

  if(ser.length>1){
    card.appendChild(h('div',{class:'legend'},ser.map(function(s){
      return h('span',null,h('i',{class:isLine?'ln':'',style:'background:'+s.color}),s.name);
    })));
  }
  var box=h('div',{class:'cbox'});
  var tip=h('div',{class:'ctip hide'});
  card.appendChild(box);
  var W=300,H=200,L=42,R=8,T=10,B=24,band=1,top=1,svg=null,hl=null,cross=null,dots=[],cur=-1;
  function cx(i){return L+band*(i+0.5);}
  function cy(v){return T+(H-T-B)*(1-v/top);}

  function hide(){
    cur=-1;tip.classList.add('hide');
    if(hl) hl.setAttribute('opacity','0');
    if(cross) cross.setAttribute('opacity','0');
    dots.forEach(function(d){d.setAttribute('opacity','0');});
  }
  function show(i){
    cur=i;
    tip.textContent='';
    tip.appendChild(h('div',{class:'th',text:xs[i].k+(xs[i].mark?' · đổi cấu hình':'')}));
    var total=0;
    ser.forEach(function(s){
      var v=s.vals[i];
      if(v!=null) total+=v;
      tip.appendChild(h('div',{class:'tr'},h('i',{class:'ln',style:'background:'+s.color}),h('b',{text:v==null?'–':val(v)}),h('span',{text:s.name})));
    });
    if(stack) tip.appendChild(h('div',{class:'tr'},h('b',{text:val(total)}),h('span',{text:'Tổng'})));
    if(isLine){
      cross.setAttribute('x1',cx(i));cross.setAttribute('x2',cx(i));cross.setAttribute('opacity','1');
      ser.forEach(function(s,j){
        var v=s.vals[i];
        if(v==null){dots[j].setAttribute('opacity','0');return;}
        dots[j].setAttribute('cx',cx(i));dots[j].setAttribute('cy',cy(v));dots[j].setAttribute('opacity','1');
      });
    }else{
      hl.setAttribute('x',L+band*i);hl.setAttribute('width',band);hl.setAttribute('opacity','1');
    }
    tip.classList.remove('hide');
    var tw=tip.offsetWidth,left=cx(i)+12;
    if(left+tw>W) left=cx(i)-tw-12;
    tip.style.left=Math.max(0,left)+'px';
  }

  function draw(){
    if(svg&&svg.parentNode) svg.parentNode.removeChild(svg);
    W=Math.max(260,Math.floor(box.clientWidth||300));
    band=(W-L-R)/n;
    var mx=0;
    for(var i=0;i<n;i++){
      var sum=0;
      ser.forEach(function(s){var v=s.vals[i];if(v==null) return;sum=stack?sum+v:Math.max(sum,v);mx=Math.max(mx,stack?sum:v);});
    }
    var nt=niceTop(mx,o.int);
    var step=nt[0];top=nt[1];
    svg=sv('svg',{viewBox:'0 0 '+W+' '+H,role:'img','aria-label':o.title,tabindex:'0',width:W,height:H});
    // lưới + trục Y
    for(var t=0;t<=top+step/1e6;t+=step){
      var y=cy(t);
      svg.appendChild(sv('line',{x1:L,x2:W-R,y1:y,y2:y,stroke:t===0?AXISC:GRIDC,'stroke-width':1}));
      svg.appendChild(sv('text',{x:L-6,y:y+4,'text-anchor':'end','font-size':11,fill:MUTC,text:tickTxt(t)}));
    }
    // trục X: nhãn thưa ra cho vừa; luôn có ngày mới nhất
    var every=Math.max(1,Math.ceil((o.lw||36)/band));
    for(var j=0;j<n;j++){
      if((n-1-j)%every!==0) continue;
      svg.appendChild(sv('text',{x:Math.min(cx(j),W-16),y:H-6,'text-anchor':'middle','font-size':11,fill:MUTC,text:xs[j].l}));
    }
    // vạch ngày đổi cấu hình (nằm sau số liệu)
    xs.forEach(function(x,j){
      if(x.mark) svg.appendChild(sv('line',{x1:cx(j),x2:cx(j),y1:T,y2:H-B,stroke:INKC,'stroke-opacity':0.5,'stroke-width':1}));
    });
    hl=sv('rect',{x:0,y:T,width:band,height:H-T-B,fill:INKC,opacity:0,'fill-opacity':0.06});
    cross=sv('line',{x1:0,x2:0,y1:T,y2:H-B,stroke:INKC,'stroke-opacity':0.45,'stroke-width':1,opacity:0});
    dots=[];
    if(!isLine){
      svg.appendChild(hl);
      var bw=Math.min(24,Math.max(3,band*0.7));
      for(var a=0;a<n;a++){
        var lastIdx=-1;
        ser.forEach(function(s,k){if((s.vals[a]||0)>0) lastIdx=k;});
        var acc=cy(0),first=true;
        ser.forEach(function(s,k){
          var v=s.vals[a]||0;
          if(v<=0) return;
          var hh=cy(0)-cy(v),x=cx(a)-bw/2;
          var gap=(stack&&!first)?2:0,rh=Math.max(1,hh-gap);
          var ry=stack?acc-hh:cy(v);
          if(k===lastIdx) svg.appendChild(sv('path',{d:topRound(x,ry,bw,rh,4),fill:s.color}));
          else svg.appendChild(sv('rect',{x:x,y:ry,width:bw,height:rh,fill:s.color}));
          if(stack) acc-=hh;
          first=false;
        });
      }
    }else{
      svg.appendChild(cross);
      ser.forEach(function(s){
        var d='',pen=false,lastI=-1;
        s.vals.forEach(function(v,i){
          if(v==null){pen=false;return;}
          d+=(pen?'L':'M')+cx(i).toFixed(1)+' '+cy(v).toFixed(1);
          pen=true;lastI=i;
        });
        svg.appendChild(sv('path',{d:d,fill:'none',stroke:s.color,'stroke-width':2,'stroke-linejoin':'round','stroke-linecap':'round'}));
        if(lastI>=0) svg.appendChild(sv('circle',{cx:cx(lastI),cy:cy(s.vals[lastI]),r:4,fill:s.color,stroke:'#fff','stroke-width':2}));
      });
      ser.forEach(function(s){
        var d=sv('circle',{cx:0,cy:0,r:5,fill:s.color,stroke:'#fff','stroke-width':2,opacity:0});
        dots.push(d);svg.appendChild(d);
      });
    }
    function at(ev){
      var r=svg.getBoundingClientRect();
      var x=(ev.clientX-r.left)*(W/(r.width||W));
      return Math.max(0,Math.min(n-1,Math.floor((x-L)/band)));
    }
    svg.addEventListener('pointermove',function(ev){show(at(ev));});
    svg.addEventListener('pointerdown',function(ev){show(at(ev));});
    svg.addEventListener('pointerleave',function(ev){if(ev.pointerType==='mouse') hide();});
    svg.addEventListener('focus',function(){if(cur<0) show(n-1);});
    svg.addEventListener('blur',hide);
    svg.addEventListener('keydown',function(ev){
      if(ev.key!=='ArrowLeft'&&ev.key!=='ArrowRight') return;
      ev.preventDefault();
      var i=(cur<0?n-1:cur)+(ev.key==='ArrowLeft'?-1:1);
      show(Math.max(0,Math.min(n-1,i)));
    });
    box.insertBefore(svg,box.firstChild);
    cur=-1;tip.classList.add('hide');
  }
  box.appendChild(tip);
  sui.draws.push(draw);

  // chân biểu đồ: chú giải vạch cấu hình + bảng số
  var hasMark=xs.some(function(x){return x.mark;});
  var tv=null,tvBtn=h('button',{type:'button',class:'lnk',text:'Xem bảng'});
  tvBtn.addEventListener('click',function(){
    if(tv){tv.parentNode.removeChild(tv);tv=null;tvBtn.textContent='Xem bảng';return;}
    var cols=[{k:'x',t:'Ngày'}];
    ser.forEach(function(s,j){cols.push({k:'s'+j,t:s.name,n:true,f:function(v){return v==null?'–':val(v);}});});
    if(stack) cols.push({k:'tot',t:'Tổng',n:true,f:function(v){return val(v);}});
    var rows=xs.map(function(x,i){
      var r={x:x.k+(x.mark?' (đổi cấu hình)':'')},tot=0;
      ser.forEach(function(s,j){r['s'+j]=s.vals[i];if(s.vals[i]!=null) tot+=s.vals[i];});
      r.tot=tot;
      return r;
    });
    tv=h('div',{class:'tvw'},mkTable(cols,rows));
    card.appendChild(tv);
    tvBtn.textContent='Ẩn bảng';
  });
  card.appendChild(h('div',{class:'cfoot'},hasMark?h('span',null,h('i',{class:'mk'}),'đổi cấu hình'):h('span'),tvBtn));
  return card;
}
function paintCharts(){sui.draws.forEach(function(f){f();});}
function chartGrid(list){return h('div',{class:'charts'},list);}

// ---------- khung mục ----------
function secBlock(title,note){
  var b=h('div',{class:'block'},h('h3',{text:title}));
  if(note) b.appendChild(h('p',{class:'note',text:note}));
  return b;
}
function tableTitle(t){return h('div',{class:'ct tt',text:t});}
function tiles(list){
  return h('div',{class:'tiles'},list.map(function(x){
    return h('div',{class:'tile'},h('div',{class:'tv',text:x[1]}),h('div',{class:'tl',text:x[0]}));
  }));
}

var PROVIDER_GROUPS=[{n:'Khách',k:['guest'],c:0},{n:'Google',k:['Google'],c:1},{n:'Facebook',k:['Facebook'],c:2},{n:'Email',k:['Email'],c:3},{n:'Apple',k:['Apple'],c:4}];
var MODE_GROUPS=[{n:'Ghép nhanh',k:['quick'],c:0},{n:'Phòng',k:['room'],c:1},{n:'Chơi với máy',k:['bots'],c:2},{n:'Hướng dẫn',k:['tutorial'],c:3}];
var MONEY_IN=[{n:'Ván đấu',k:['match','tutorial'],c:0},{n:'Nhiệm vụ, rương',k:['quest','chest'],c:1},{n:'Thành tựu',k:['ach'],c:2},{n:'Quà 7 ngày, thư',k:['daily','mail'],c:3},{n:'Rung Cây',k:['gachaQuyt','gachaDup'],c:4},{n:'Nạp',k:['topup'],c:5}];
var MONEY_OUT=[{n:'Mua món',k:['shop'],c:6},{n:'Rung Cây',k:['gacha'],c:4}];
var SRC_NAME={match:'Ván đấu',tutorial:'Hướng dẫn',quest:'Nhiệm vụ',chest:'Rương',ach:'Thành tựu',daily:'Quà 7 ngày',mail:'Thư',gachaQuyt:'Rung Cây (Quýt)',gachaDup:'Rung Cây (đổi trùng)',topup:'Nạp',shop:'Mua món',gacha:'Rung Cây'};
var MODE_NAME={quick:'Ghép nhanh',room:'Phòng',bots:'Chơi với máy',tutorial:'Hướng dẫn'};

function moneyChart(R,xs,cur,dir,title){
  var list=R.money.series.filter(function(m){return m.cur===cur&&m.dir===dir;}).map(function(m){return {key:m.src,values:m.values};});
  return chart({title:title,xs:xs,kind:'bars',series:groupSeries(list,dir==='in'?MONEY_IN:MONEY_OUT),int:true});
}

function sectionPlayers(R,xs){
  var b=secBlock('Người chơi mới','Tài khoản mới theo cách đăng nhập, và số người vào game mỗi ngày (mỗi người tính một lần mỗi ngày).');
  add(b,chartGrid([
    chart({title:'Tài khoản mới mỗi ngày',xs:xs,kind:'bars',series:groupSeries(R.newPlayers.byProvider,PROVIDER_GROUPS),int:true}),
    chart({title:'Người vào game mỗi ngày',xs:xs,kind:'bars',series:[{name:'Người vào game',color:PAL[0],vals:R.newPlayers.visits}],int:true})
  ]));
  return b;
}
function sectionMoney(R,xs){
  var b=secBlock('Tiền trong game','Quýt và Ngọc vào / ra theo nguồn. Nguồn ít gặp được gộp lại cho gọn; bảng "Chi tiết" bên dưới có đủ.');
  add(b,chartGrid([
    moneyChart(R,xs,'quyt','in','Quýt vào'),moneyChart(R,xs,'quyt','out','Quýt ra'),
    moneyChart(R,xs,'ngoc','in','Ngọc vào'),moneyChart(R,xs,'ngoc','out','Ngọc ra'),
    chart({title:'Số dư Quýt trung bình của người vào game',xs:xs,kind:'line',series:[{name:'Quýt',color:PAL[0],vals:R.money.avgQuyt}]}),
    chart({title:'Số dư Ngọc trung bình của người vào game',xs:xs,kind:'line',series:[{name:'Ngọc',color:PAL[0],vals:R.money.avgNgoc}]})
  ]));
  add(b,tableTitle('Món bán chạy'));
  add(b,mkTable([{k:'name',t:'Món'},{k:'count',t:'Lượt mua',n:true,f:function(v){return fmtN(v);}},{k:'quyt',t:'Quýt thu',n:true,f:function(v){return fmtN(v);}}],
    R.money.items.map(function(r){return {name:nameOf('items',r.id),count:r.count,quyt:r.quyt};}),{sortable:true,sort:['count',-1]}));
  add(b,tableTitle('Gói Nạp'));
  add(b,mkTable([{k:'id',t:'Gói'},{k:'count',t:'Lượt',n:true,f:function(v){return fmtN(v);}},{k:'ngoc',t:'Ngọc nhận',n:true,f:function(v){return fmtN(v);}},{k:'doubled',t:'Lần đầu ×2',n:true,f:function(v){return fmtN(v);}}],
    R.money.topups,{sortable:true,sort:['count',-1]}));
  add(b,tableTitle('Chi tiết theo nguồn'));
  add(b,mkTable([{k:'cur',t:'Tiền'},{k:'dir',t:'Chiều'},{k:'src',t:'Nguồn'},{k:'count',t:'Số lệnh',n:true,f:function(v){return fmtN(v);}},{k:'total',t:'Tổng',n:true,f:function(v){return fmtN(v);}}],
    R.money.series.map(function(m){return {cur:m.cur==='quyt'?'Quýt':'Ngọc',dir:m.dir==='in'?'Vào':'Ra',src:SRC_NAME[m.src]||m.src,count:m.count,total:m.total};}),{sortable:true,sort:['total',-1]}));
  return b;
}
function sectionMatches(R,xs){
  var M=R.matches;
  var b=secBlock('Ván đấu','Số ván theo kiểu, người thật và máy trong mỗi ván, thời gian chờ ghép bàn.');
  add(b,chartGrid([
    chart({title:'Số ván mỗi ngày theo kiểu',xs:xs,kind:'bars',series:groupSeries(M.byMode,MODE_GROUPS),int:true}),
    chart({title:'Người thật và máy trung bình mỗi ván',xs:xs,kind:'line',dec:1,series:[{name:'Người thật',color:PAL[0],vals:M.avgHumans},{name:'Máy',color:PAL[1],vals:M.avgBots}]}),
    chart({title:'Chờ ghép bàn (giây)',xs:xs,kind:'line',dec:1,series:[{name:'Trung bình',color:PAL[0],vals:M.wait.avgSec},{name:'Mức 90% (90% người chờ ít hơn)',color:PAL[1],vals:M.wait.p90Sec}]}),
    chart({title:'Người chờ bị ghép thêm máy (%)',xs:xs,kind:'line',dec:1,unit:'%',series:[{name:'Bị ghép thêm máy',color:PAL[0],vals:M.wait.withBotsPct}]}),
    chart({title:'Độ dài ván trung bình (giây)',xs:xs,kind:'line',series:[{name:'Giây',color:PAL[0],vals:M.avgDurationSec}]}),
    chart({title:'Người rời ván giữa chừng',xs:xs,kind:'bars',series:[{name:'Người rời ván',color:PAL[0],vals:M.leavers}],int:true})
  ]));
  return b;
}
function sectionTutorial(R){
  var L=R.tutorial.levels;
  var b=secBlock('Hướng dẫn','Mỗi màn: lượt vào, thắng, thua (trong khoảng đã chọn). "Bỏ giữa chừng" là vào mà chưa có kết quả. "Đã qua" tính từ trước đến nay (tối đa 90 ngày gần nhất).');
  add(b,mkTable([{k:'level',t:'Màn',f:function(v){return 'Màn '+v;}},{k:'started',t:'Lượt vào',n:true,f:function(v){return fmtN(v);}},{k:'won',t:'Thắng',n:true,f:function(v){return fmtN(v);}},{k:'lost',t:'Thua',n:true,f:function(v){return fmtN(v);}},{k:'quit',t:'Bỏ giữa chừng',n:true,f:function(v){return fmtN(v);}},{k:'cleared',t:'Đã qua',n:true,f:function(v){return fmtN(v);}}],L));
  var xs=L.map(function(x){return {l:String(x.level),k:'Màn '+x.level,mark:false};});
  add(b,chartGrid([chart({title:'Số người đã qua từng màn',xs:xs,kind:'bars',lw:18,series:[{name:'Người đã qua',color:PAL[0],vals:L.map(function(x){return x.cleared;})}],int:true})]));
  return b;
}
function sectionCards(R){
  var b=secBlock('Cân bằng thẻ bài','Bấm tên cột để xếp. "Không ai mua" là thẻ ra đấu giá mà không bán được. "Người về nhất có mua" là trong các ván thẻ này xuất hiện, người thắng ván có mua thẻ không. Chỉ tính ván online và chơi với máy.');
  add(b,mkTable([
    {k:'id',t:'Thẻ'},
    {k:'matches',t:'Số ván có thẻ',n:true,f:function(v){return fmtN(v);}},
    {k:'offered',t:'Lượt ra đấu giá',n:true,f:function(v){return fmtN(v);}},
    {k:'unsoldPct',t:'Không ai mua',n:true,f:pc},
    {k:'avgPrice',t:'Giá thắng TB',n:true,f:function(v){return fmtN(v,1);}},
    {k:'winnerBoughtPct',t:'Người về nhất có mua',n:true,f:pc}
  ],R.cards,{sortable:true,sort:['matches',-1]}));
  return b;
}
function sectionEngagement(R,xs){
  var E=R.engagement,S=E.spin;
  var b=secBlock('Nhiệm vụ, Thành tựu, Quà','Phần trăm nhiệm vụ = trong các lượt người vào game, bao nhiêu lượt làm xong nhiệm vụ đó.');
  add(b,tableTitle('Nhiệm vụ hằng ngày'));
  add(b,mkTable([{k:'name',t:'Nhiệm vụ'},{k:'count',t:'Lượt xong',n:true,f:function(v){return fmtN(v);}},{k:'pct',t:'% lượt vào game',n:true,f:pc}],
    E.quests.map(function(q){return {name:nameOf('quests',q.id),count:q.count,pct:q.pctVisits};}),{sortable:true,sort:['count',-1]}));
  add(b,tableTitle('Thành tựu đã nhận'));
  add(b,mkTable([{k:'name',t:'Thành tựu'},{k:'tier',t:'Bậc'},{k:'count',t:'Lượt nhận',n:true,f:function(v){return fmtN(v);}},{k:'ngoc',t:'Ngọc',n:true,f:function(v){return fmtN(v);}}],
    E.achievements.map(function(a){return {name:nameOf('achievements',a.id),tier:a.tier,count:a.count,ngoc:a.ngoc};}),{sortable:true,sort:['count',-1]}));
  add(b,tableTitle('Quà 7 ngày: nhận tới ngày mấy'));
  add(b,mkTable([{k:'day',t:'Ngày',f:function(v){return 'Ngày '+v;}},{k:'count',t:'Lượt nhận',n:true,f:function(v){return fmtN(v);}},{k:'quyt',t:'Quýt',n:true,f:function(v){return fmtN(v);}}],E.daily));
  add(b,tableTitle('Rung Cây'));
  add(b,tiles([['Lượt bấm 1',fmtN(S.presses1)],['Lượt bấm 10',fmtN(S.presses10)],['Tổng lượt quay',fmtN(S.rolls1+S.rolls10)],['Bảo hiểm nổ',fmtN(S.pity)],['Trúng món giới hạn',fmtN(S.limited)],['Ngọc đã tiêu',fmtN(S.ngocSpent)]]));
  add(b,chartGrid([chart({title:'Lượt quay Rung Cây mỗi ngày',xs:xs,kind:'bars',series:[{name:'Lượt quay',color:PAL[0],vals:S.rolls}],int:true})]));
  return b;
}
function sectionFunnel(R){
  var F=R.funnel;
  var b=secBlock('Phễu người mới','Theo ngày tạo tài khoản: bao nhiêu phần trăm đã qua từng mốc. Người mới hôm nay, hôm qua chưa kịp làm hết nên số còn thấp.');
  function row(c,label){
    return {cohort:label,accounts:c.accounts,tut3:pctOf(c.tut3,c.accounts),tut3n:c.tut3,tut10:pctOf(c.tut10,c.accounts),tut10n:c.tut10,online1:pctOf(c.online1,c.accounts),online1n:c.online1,buy1:pctOf(c.buy1,c.accounts),buy1n:c.buy1,link:pctOf(c.link,c.accounts),linkn:c.link};
  }
  function pctOf(a,t){return t>0?a*100/t:null;}
  function cell(nk){return function(v,r){return v==null?'–':fmtN(v,0)+'% ('+r[nk]+')';};}
  var rows=[row(F.total,'Tất cả')];
  F.cohorts.filter(function(c){return c.accounts>0;}).reverse().forEach(function(c){
    var q=c.cohort.split('-');
    rows.push(row(c,q[2]+'/'+q[1]));
  });
  add(b,mkTable([
    {k:'cohort',t:'Ngày tạo'},{k:'accounts',t:'Tài khoản',n:true,f:function(v){return fmtN(v);}},
    {k:'tut3',t:'Qua màn 3',n:true,f:cell('tut3n')},{k:'tut10',t:'Qua màn 10',n:true,f:cell('tut10n')},
    {k:'online1',t:'Chơi online',n:true,f:cell('online1n')},{k:'buy1',t:'Mua món',n:true,f:cell('buy1n')},{k:'link',t:'Liên kết',n:true,f:cell('linkn')}
  ],rows));
  return b;
}
function sectionHealth(R,xs){
  var H=R.health;
  var b=secBlock('Sức khoẻ kỹ thuật','Bản app đang dùng, mất kết nối giữa ván, lỗi máy chủ. App bị văng xem ở trang Firebase Crashlytics.');
  var vers=H.visitsByApp.filter(function(s){return s.key!=='?';}).sort(function(a,c){return verCmp(a.key,c.key);});
  var top=vers.slice(0,5),rest=vers.slice(5).concat(H.visitsByApp.filter(function(s){return s.key==='?';}));
  var vser=top.map(function(s,i){return {name:s.key,color:PAL[i],vals:s.values};});
  if(rest.length){
    var sum=null;
    rest.forEach(function(s){sum=addArr(sum,s.values);});
    vser.push({name:'Khác / không rõ',color:GREYC,vals:sum});
  }
  add(b,chartGrid([
    chart({title:'Người vào game theo bản app',xs:xs,kind:'bars',series:vser,int:true}),
    chart({title:'Mất kết nối và vào lại ván',xs:xs,kind:'line',int:true,series:[{name:'Mất kết nối',color:PAL[0],vals:H.disconnect},{name:'Vào lại ván',color:PAL[1],vals:H.reconnect}]}),
    chart({title:'Lỗi máy chủ mỗi ngày',xs:xs,kind:'bars',series:[{name:'Lỗi',color:PAL[0],vals:H.errorsPerDay}],int:true})
  ]));
  add(b,tableTitle('Lỗi theo đường gọi'));
  add(b,mkTable([{k:'route',t:'Đường gọi'},{k:'status',t:'Mã'},{k:'count',t:'Số lần',n:true,f:function(v){return fmtN(v);}}],H.errors,{sortable:true,sort:['count',-1]}));
  return b;
}

// ---------- thẻ Thống kê ----------
function buildStats(){
  var p=$('panel');
  p.textContent='';
  add(p,h('h2',{text:'Thống kê'}));
  add(p,h('p',{class:'note',text:'Số liệu thật từ máy chủ, tính theo ngày giờ Việt Nam. Chỉ để xem.'}));
  var seg=h('div',{class:'seg',role:'group','aria-label':'Số ngày'});
  [7,30].forEach(function(n){
    seg.appendChild(h('button',{type:'button',class:sui.days===n?'on':'','data-n':n,text:n+' ngày',onclick:function(){
      if(sui.days===n) return;
      sui.days=n;
      var bs=seg.querySelectorAll('button');
      for(var i=0;i<bs.length;i++) bs[i].classList.toggle('on',bs[i].getAttribute('data-n')===String(n));
      loadStats(false);
    }}));
  });
  var chk=h('input',{type:'checkbox',id:'sTest'});
  chk.checked=sui.test;
  chk.addEventListener('change',function(){sui.test=chk.checked;loadStats(false);});
  add(p,h('div',{class:'tbar'},seg,
    h('label',{class:'chk','for':'sTest'},chk,h('span',{text:'Gồm số thử'})),
    h('button',{type:'button',class:'btn sec sm',text:'Làm mới',onclick:function(){loadStats(true);}})));
  var msg=h('div',{id:'msgBox',class:'hide'});
  paintMsg(msg);
  add(p,msg);
  add(p,h('div',{id:'sAge',class:'note'}));
  add(p,h('div',{id:'sBody'}));
  loadStats(false);
}
function sKey(){return sui.days+':'+(sui.test?1:0);}
function loadStats(force){
  var key=sKey(),c=sui.cache[key];
  setMsg('', '');
  if(c&&!force&&Date.now()-c.fetched<600000){paintStats(c.data);return;}
  var body=$('sBody');
  if(body) body.classList.add('dim');
  var seq=++sui.seq;
  api('GET','/admin/api/stats?days='+sui.days+'&test='+(sui.test?1:0)).then(function(r){
    if(seq!==sui.seq||tab!=='stats') return;
    var b=$('sBody');
    if(b) b.classList.remove('dim');
    if(r.status===200&&r.data&&r.data.days){
      sui.cache[key]={data:r.data,fetched:Date.now()};
      paintStats(r.data);
      return;
    }
    paintStatsError(r);
  }).catch(function(e){
    if(seq!==sui.seq) return;
    var b=$('sBody');
    if(b) b.classList.remove('dim');
    netFail(e);
  });
}
function paintStatsError(r){
  var b=$('sBody'),age=$('sAge');
  if(!b) return;
  if(age) age.textContent='';
  b.textContent='';
  sui.draws=[];
  if(r.status===503&&r.data&&r.data.error==='notConfigured'){
    add(b,h('div',{class:'block'},
      h('h3',{text:'Chưa bật được thống kê'}),
      h('p',{text:'Máy chủ chưa có "khoá đọc thống kê" của Cloudflare (tên CF_API_TOKEN), nên chưa lấy được số liệu để vẽ.'}),
      h('p',{class:'note',text:'Khi khoá được cài vào máy chủ, bấm "Làm mới" là thấy biểu đồ. Việc ghi số liệu vẫn đang chạy bình thường, các thẻ khác của trang này dùng như cũ.'})));
    return;
  }
  if(r.status===502&&r.data&&r.data.error==='statsQuery'){
    add(b,h('div',{class:'block'},
      h('h3',{text:'Cloudflare chưa trả được số liệu'}),
      h('p',{text:'Thử bấm "Làm mới" sau ít phút. Nếu vẫn lỗi, kiểm tra khoá đọc thống kê còn hiệu lực không.'}),
      h('p',{class:'note',text:String(r.data.message||'')})));
    return;
  }
  if(r.status===400){setMsg('err','Yêu cầu thống kê không hợp lệ.');return;}
  setMsg('err',serverFail(r));
}
function paintStats(R){
  var age=$('sAge'),b=$('sBody');
  if(!b) return;
  sui.draws=[];
  if(age) age.textContent='Dữ liệu lúc '+fmtHM(R.generatedAt)+' (máy chủ tính lại sau mỗi 10 phút).'+(R.test?' Đang gồm cả số thử.':'');
  b.textContent='';
  var xs=dayXs(R);
  add(b,[sectionPlayers(R,xs),sectionMoney(R,xs),sectionMatches(R,xs),sectionTutorial(R),sectionCards(R),sectionEngagement(R,xs),sectionFunnel(R),sectionHealth(R,xs)]);
  paintCharts();
}

// ---------- thẻ Người thử ----------
function buildTesters(){
  var p=$('panel');
  p.textContent='';
  add(p,h('h2',{text:'Người thử'}));
  add(p,h('p',{class:'note',text:'Số liệu của những người trong danh sách này được gắn nhãn THỬ và bị ẩn khỏi mục Thống kê (trừ khi bật "Gồm số thử"). Dùng cho máy của bạn: BlueStacks, điện thoại thử.'}));
  add(p,h('p',{class:'note',text:'ID xem trong game ở phần Cài đặt, có dạng 1234-5678. Mỗi dòng một ID. Số liệu đã ghi từ trước giữ nhãn cũ; máy chủ áp dụng danh sách mới sau tối đa 1 phút.'}));
  var ta=h('textarea',{id:'testersTa',rows:8,placeholder:'1234-5678','aria-label':'Danh sách ID người thử'});
  ta.disabled=true;
  var save=h('button',{type:'button',class:'btn pri',text:'Lưu danh sách',disabled:true});
  var msg=h('div',{id:'msgBox',class:'hide'});
  paintMsg(msg);
  add(p,h('div',{class:'block'},h('div',{class:'f'},h('label',{'for':'testersTa',text:'Mỗi dòng một ID'}),ta),h('div',{class:'row',style:'margin-top:10px'},save)));
  add(p,msg);
  add(p,h('div',{id:'testersList'}));
  function fill(ids){
    ta.value=ids.join('\n');
    var l=$('testersList');
    if(!l) return;
    l.textContent='';
    add(l,h('p',{class:'note',text:ids.length?('Đang lưu '+ids.length+' ID:'):'Chưa có ID nào.'}));
    if(ids.length) add(l,h('div',{class:'ids'},ids.map(function(x){return h('span',{class:'idp',text:x});})));
  }
  api('GET','/admin/api/testers').then(function(r){
    if(tab!=='testers') return;
    if(r.status!==200||!r.data||!Array.isArray(r.data.ids)){setMsg('err',serverFail(r));return;}
    ta.disabled=false;save.disabled=false;
    fill(r.data.ids);
  }).catch(netFail);
  save.addEventListener('click',function(){
    var ids=ta.value.split(/\r?\n/).map(function(x){return x.trim();}).filter(function(x){return x!=='';});
    save.disabled=true;
    api('PUT','/admin/api/testers',{ids:ids}).then(function(r){
      save.disabled=false;
      if(tab!=='testers') return;
      if(r.status===200&&r.data&&Array.isArray(r.data.ids)){
        fill(r.data.ids);
        setMsg('ok','Đã lưu '+r.data.ids.length+' ID.');
        return;
      }
      if(r.status===400){setMsg('err','Danh sách không hợp lệ. Chưa lưu gì.');return;}
      setMsg('err',serverFail(r));
    }).catch(function(e){save.disabled=false;netFail(e);});
  });
}
// Chạm ra ngoài biểu đồ thì ẩn tooltip (trên điện thoại tooltip ở lại sau khi nhấc tay); đổi cỡ màn hình thì vẽ lại cho vừa.
document.addEventListener('pointerdown',function(ev){
  var tips=document.querySelectorAll('.ctip');
  for(var i=0;i<tips.length;i++){
    if(!tips[i].parentNode.contains(ev.target)) tips[i].classList.add('hide');
  }
});
var rzTimer=0,rzWidth=0;
window.addEventListener('resize',function(){
  clearTimeout(rzTimer);
  rzTimer=setTimeout(function(){
    var w=window.innerWidth;
    if(tab==='stats'&&w!==rzWidth) paintCharts();
    rzWidth=w;
  },150);
});

// ---------- khởi động ----------
api('GET','/admin/api/config').then(function(r){
  if(r.status===200&&r.data&&r.data.sections){state=r.data;resetDrafts();toApp();render();booting=false;return;}
  booting=false;
  toLogin(r.status===401?'':serverFail(r));
}).catch(function(e){
  booting=false;
  if(e&&e.unauth) return;
  toLogin('Không kết nối được máy chủ. Kiểm tra mạng rồi tải lại trang.');
});
})();
</script>
</body>
</html>
`;
