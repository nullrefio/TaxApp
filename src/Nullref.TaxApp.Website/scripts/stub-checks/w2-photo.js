// Before the account: take a photo of a W-2 and read it ON THE PHONE (Tesseract in the browser). The photo must never be
// sent to the API, and the replica must fill from it. Needs the built site (npm run build).
const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.gz':'application/gzip','.json':'application/json','.wasm':'application/wasm','.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4308);
const parsed = { taxYear:2025, employee:{firstName:'Avery',lastName:'Alvarez',ssn:null,ssnLast4:null,state:'TX'}, employer:{name:'Acme Co',ein:'12-3456789'},
  box1Wages:52000.5, box2FederalTaxWithheld:4000, box7SocialSecurityTips:0, box8AllocatedTips:0, box10DependentCareBenefits:0,
  box12Entries:[{code:'D',amount:1200}], isStatutoryEmployee:false, hasRetirementPlan:true, hasThirdPartySickPay:false, warnings:[] };
let saved=[], posted=[], headers=[], claimed=false, signedUp=false;
(async()=>{
 fs.writeFileSync('/tmp/w2.pdf','%PDF-1.4 fake');
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('pageerror',e=>errors.push(String(e))); p.on('console',m=>{ if(m.type()==='error') console.log('console:',m.text().slice(0,300)); }); p.on('requestfailed',r=>console.log('failed:',r.url()));
 await p.route('**/api/v1/**', async route=>{
  const u=new URL(route.request().url()); const m=route.request().method(); const pa=u.pathname.replace('/api/v1','');
  const json=(o,s=200)=>route.fulfill({status:s,contentType:'application/json',body:JSON.stringify(o)});
  if(pa.startsWith('/browser-session')) headers.push(pa+':'+(route.request().headers()['x-browser-session']||'none'));
  if(pa==='/browser-session' && m==='POST') return json({token:'tok-1',expiresTimestamp:'2026-12-05T00:00:00'});
  if(pa==='/browser-session' && m==='GET') return json({expiresTimestamp:'',isClaimed:false,answers:{yesNo:{},jobCount:null},w2List:saved});
  if(pa==='/browser-session/answers') return json(route.request().postDataJSON());
  if(pa==='/browser-session/w2/read') return json(parsed);
  if(pa==='/browser-session/w2' && m==='POST'){ const body=route.request().postDataJSON(); posted.push(JSON.stringify(body)); const row={...body,browserSessionW2Id:'w-'+(saved.length+1)}; saved.push(row); return json(row); }
  if(pa.startsWith('/browser-session/w2/') && m==='DELETE'){ const id=pa.split('/').pop(); saved=saved.filter(x=>x.browserSessionW2Id!==id); return route.fulfill({status:204}); }
  if(pa==='/browser-session/claim'){ claimed=true; return json({expiresTimestamp:'',isClaimed:true,answers:{yesNo:{},jobCount:null},w2List:saved}); }
  if(pa==='/account' && m==='POST'){ signedUp=true; return json({accessToken:'t',expiresTimestamp:new Date(Date.now()+3.6e6).toISOString(),account:{accountId:'a',email:'new@x.io',isEmailVerified:false}}); }
  if(pa==='/tax-year/2025') return json({taxYear:2025,isFinal:true,charitableCapSingle:1000,charitableCapMarriedFilingJointly:2000});
  if(pa==='/tax-return' && m==='GET') return json({items:[]});
  return json({},404);
 });
 const url=()=>new URL(p.url()).pathname;
 const yes=()=>p.click('button:has-text("Yes")'), no=()=>p.click('button:has-text("No")');
 await p.goto('http://localhost:4308/'); await p.click('text=Start my 2025 return'); await p.waitForSelector('text=Did you get a W-2');
 await yes(); await p.waitForSelector('text=How many W-2s'); await p.click('button:has-text("1")');
 while(true){ await p.waitForTimeout(150); if(url()==='/check/done') break; const h=await p.locator('h1').innerText(); await (/citizen or resident|printing your return/.test(h)? yes(): no()); }
 await p.waitForSelector('text=Good news');
 await p.click('text=Add my W-2 now'); await p.waitForSelector('text=Add your W-2'); console.log('1 at', url());
 
 // A drawn W-2 section: labels with the amounts under them, plus an SSN that must not be read.
 const sheet=await ctx.newPage(); await sheet.setViewportSize({width:1100,height:700});
 await sheet.setContent(`<body style="margin:0;background:#fff;font:22px Arial;color:#000"><div style="position:relative;width:1100px;height:700px">
  <div style="position:absolute;left:40px;top:30px">a Employee's social security number 123-45-6789</div>
  <div style="position:absolute;left:40px;top:90px">b Employer identification number (EIN) 12-3456789</div>
  <div style="position:absolute;left:40px;top:200px">1 Wages, tips, other compensation</div><div style="position:absolute;left:80px;top:240px;font-size:30px">52000.50</div>
  <div style="position:absolute;left:560px;top:200px">2 Federal income tax withheld</div><div style="position:absolute;left:600px;top:240px;font-size:30px">4000.00</div>
  <div style="position:absolute;left:40px;top:340px">3 Social security wages</div><div style="position:absolute;left:80px;top:380px;font-size:30px">52000.50</div>
  <div style="position:absolute;left:560px;top:340px">4 Social security tax withheld</div><div style="position:absolute;left:600px;top:380px;font-size:30px">3224.03</div>
  <div style="position:absolute;left:40px;top:480px">5 Medicare wages and tips</div><div style="position:absolute;left:80px;top:520px;font-size:30px">52000.50</div>
  <div style="position:absolute;left:560px;top:480px">6 Medicare tax withheld</div><div style="position:absolute;left:600px;top:520px;font-size:30px">754.01</div>
  <div style="position:absolute;left:900px;top:30px">2025</div></div></body>`);
 await sheet.screenshot({path:'/tmp/w2-photo.png'}); await sheet.close();
 const sent=[]; p.on('request',r=>{ if(/\/browser-session\/w2\/read/.test(r.url())) sent.push(r.url()); });
 await p.setInputFiles('input[type=file]','/tmp/w2-photo.png');
 await p.waitForSelector('text=Check your W-2',{timeout:60000}).catch(async e=>{ console.log('BODY:',(await p.locator('main').innerText()).slice(0,400)); throw e; }); console.log('2 replica shown from photo');
 const v=async id=>p.inputValue('#'+id);
 const got={ box1:await v('w2-box1'), box2:await v('w2-box2'), box3:await v('w2-box3'), box4:await v('w2-box4'), box5:await v('w2-box5'), box6:await v('w2-box6'), ein:await v('w2-ein') };
 console.log(got);
 const exp={box1:'52000.50',box2:'4000.00',box3:'52000.50',box4:'3224.03',box5:'52000.50',box6:'754.01',ein:'12-3456789'};
 const bad=Object.keys(exp).filter(k=>got[k].replace(/,/g,'')!==exp[k]);
 console.log('all boxes read:', bad.length===0, bad.join(','));
 console.log('photo sent to API:', sent.length>0);
 const html=await p.content(); console.log('ssn shown anywhere:', html.includes('123-45-6789'));
 console.log('errors', errors);
 await b.close(); server.close();
})();
