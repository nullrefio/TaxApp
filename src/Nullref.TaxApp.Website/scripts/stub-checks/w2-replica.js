// Before the account: upload a W-2 PDF, check it on the replica page, save the checked values to the session, and
// move them to the account on sign-up. The Social Security number must never appear in a request or an input.
const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4307);
const parsed = { taxYear:2025, employee:{firstName:'Avery',lastName:'Alvarez',ssn:null,ssnLast4:null,state:'TX'}, employer:{name:'Acme Co',ein:'12-3456789'},
  box1Wages:52000.5, box2FederalTaxWithheld:4000, box7SocialSecurityTips:0, box8AllocatedTips:0, box10DependentCareBenefits:0,
  box12Entries:[{code:'D',amount:1200}], isStatutoryEmployee:false, hasRetirementPlan:true, hasThirdPartySickPay:false, warnings:[] };
let saved=[], posted=[], headers=[], claimed=false, signedUp=false;
(async()=>{
 fs.writeFileSync('/tmp/w2.pdf','%PDF-1.4 fake');
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('pageerror',e=>errors.push(String(e)));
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
 await p.goto('http://localhost:4307/'); await p.click('text=Start my 2025 return'); await p.waitForSelector('text=Did you get a W-2');
 await yes(); await p.waitForSelector('text=How many W-2s'); await p.click('button:has-text("1")');
 while(true){ await p.waitForTimeout(150); if(url()==='/check/done') break; const h=await p.locator('h1').innerText(); await (/citizen or resident|printing your return/.test(h)? yes(): no()); }
 await p.waitForSelector('text=Good news');
 await p.click('text=Add my W-2 now'); await p.waitForSelector('text=Add your W-2'); console.log('1 at', url());
 console.log('privacy promise shown:', await p.locator('text=Your Social Security number stays private').count()===1);
 await p.setInputFiles('input[type=file]','/tmp/w2.pdf'); await p.waitForSelector('text=Check your W-2'); console.log('2 replica shown');
 console.log('SSN shown as stars:', await p.locator('text=***-**-****').count()===1);
 console.log('no SSN input:', await p.locator('input[id*=ssn i], input[name*=ssn i]').count()===0);
 console.log('box 1 value:', await p.inputValue('#w2-box1'), '| employer:', await p.inputValue('#w2-employer'), '| first name:', await p.inputValue('#w2-first'));

 await p.screenshot({path:'/tmp/w2-replica.png',fullPage:true});
 await p.fill('#w2-box1','53000'); // the person fixes a box
 await p.click('button:has-text("This is right")'); await p.waitForSelector('text=Your W-2s'); console.log('3 saved, back on list');
 console.log('posted body has no ssn:', !/ssn/i.test(posted[0]), '| box1 sent:', JSON.parse(posted[0]).box1Wages, '| tax year sent:', JSON.parse(posted[0]).taxYear);
 console.log('token sent in header on every session call:', headers.every(h=>h.endsWith(':tok-1')||h.startsWith('/browser-session:none')), JSON.stringify(headers));
 // a blank paper W-2 must be filled in before it can be saved
 await p.click('text=I will type it'); await p.waitForSelector('text=Check your W-2');
 await p.click('button:has-text("This is right")'); await p.waitForSelector('text=Fix these first'); console.log('4 blank form is refused with reasons');
 await p.click('button:has-text("Cancel")'); await p.waitForSelector('text=Your W-2s');
 console.log('wide:', await p.evaluate(()=>document.documentElement.scrollWidth>innerWidth));
 await p.screenshot({path:'/tmp/w2-list.png',fullPage:true});
 await p.click('text=Next: make my free account'); await p.waitForSelector('text=Make your account');
 await p.fill('input[type=email]','new@x.io'); await p.fill('input[type=password]','a long phrase of words'); await p.click('button.primary');
 await p.waitForSelector('text=Add your W-2'); await p.waitForTimeout(300);
 console.log('5 after sign-up at', url(), '| session claimed:', claimed);
 console.log('offers the W-2 already checked:', await p.locator('text=I already checked').count()===1);
 await p.screenshot({path:'/tmp/w2-start.png',fullPage:true});
 console.log('errors:',JSON.stringify(errors)); await b.close(); server.close();
})().catch(e=>{console.error(e);process.exit(1)});
