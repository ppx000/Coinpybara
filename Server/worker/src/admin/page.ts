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

var TABS=[['shop','Cửa hàng'],['gacha','Rung Cây'],['quests','Nhiệm vụ'],['achievements','Thành tựu'],['rewards','Phần thưởng'],['matchmaking','Ghép bàn'],['maintenance','Bảo trì'],['history','Lịch sử']];
var SECS=['shop','gacha','quests','achievements','rewards','matchmaking','maintenance'];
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
  var fn={shop:buildShop,gacha:buildGacha,quests:buildQuests,achievements:buildAchievements,rewards:buildRewards,matchmaking:buildMatch,maintenance:buildMaint,history:buildHistory}[tab];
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
  TABS.forEach(function(x){if(x[0]!=='history') sel.appendChild(h('option',{value:x[0],text:x[1]}));});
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
