const { chromium } = require('playwright');
const http = require('http'), fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..', 'dist', 'browser');
const types = { '.js':'text/javascript','.css':'text/css','.html':'text/html','.svg':'image/svg+xml','.ico':'image/x-icon','.woff2':'font/woff2' };
const server = http.createServer((req,res)=>{ let f=path.join(root,req.url.split('?')[0]); if(!fs.existsSync(f)||fs.statSync(f).isDirectory()) f=path.join(root,'index.html'); res.setHeader('content-type',types[path.extname(f)]||'application/octet-stream'); res.end(fs.readFileSync(f)); }).listen(4302);
const id='r1';
const state={ taxReturnId:id, taxYear:2025, status:'Draft', filingStatus:'Single',
 eligibility:{}, charitableCashGifts:0, estimatedPayments:0, studentLoanInterest:0, shortTermCapitalLossCarryover:0, longTermCapitalLossCarryover:0,
 state:'OH', hasDirectDeposit:false, dependents:[], incomeDocuments:[], w2s:[],
 filers:[{filerId:'f1',role:'Primary',firstName:'Sam',lastName:'Lee',dateOfBirth:'1990-01-01',isBlind:false,canBeClaimedAsDependent:false,isEligibleEducator:false,educatorExpenses:0,isFullTimeStudent:false,hasWorkValidSsn:true,traditionalIraContribution:0,rothIraContribution:0,retirementDistributionsTestingPeriod:0,educationExpenses:0,educationTaxFreeAssistance:0,educationClaimsAotc:false}]};
let n=0;
(async()=>{
 const b=await chromium.launch({ executablePath: process.env.E2E_CHROMIUM_PATH || undefined }); const ctx=await b.newContext({viewport:{width:360,height:780}}); const p=await ctx.newPage();
 const errors=[]; p.on('pageerror',e=>errors.push(String(e))); p.on('console',m=>{ if(m.type()==='error') errors.push(m.text()); });
 await p.addInitScript(()=>sessionStorage.setItem('taxapp.session',JSON.stringify({accessToken:'t',expiresTimestamp:new Date(Date.now()+3.6e6).toISOString(),account:{accountId:'a',email:'s@x.io'}})));
 await p.route('**/api/v1/**', async route=>{
  const u=new URL(route.request().url()); const m=route.request().method(); const pa=u.pathname.replace('/api/v1','');
  const json=(o,s=200)=>route.fulfill({status:s,contentType:'application/json',body:JSON.stringify(o)});
  if(pa==='/tax-year/2025') return json({taxYear:2025,isFinal:true,standardDeductionSingle:15750,standardDeductionMarriedFilingJointly:31500,standardDeductionHeadOfHousehold:23625,seniorAge:65,charitableCapSingle:1000,charitableCapMarriedFilingJointly:2000,childTaxCreditPerChild:2200});
  if(pa===`/tax-return/${id}` && m==='GET') return json(state);
  if(pa===`/tax-return/${id}/w2` && m==='POST'){ const w={...route.request().postDataJSON(),w2Id:'w'+(++n)}; state.w2s.push(w); return json(w,201); }
  if(pa.startsWith(`/tax-return/${id}/w2/`) && m==='PUT'){ const wid=pa.split('/').pop(); const i=state.w2s.findIndex(x=>x.w2Id===wid); state.w2s[i]={...route.request().postDataJSON(),w2Id:wid}; return json(state.w2s[i]); }
  if(pa===`/tax-return/${id}/calculation`){ const tot=state.w2s.reduce((a,w)=>a+w.box2FederalTaxWithheld,0); return json({calculationId:'c',calculatedTimestamp:new Date().toISOString(),rulesVersion:'2025',isStale:false,refundAmount:Math.round(tot*0.6),amountOwed:0,lines:[]}); }
  return json({},404);
 });
 await p.goto(`http://localhost:4302/return/${id}/w2`); await p.waitForSelector('h2.question');
 const shot=async(name)=>p.screenshot({path:`/tmp/${name}.png`,fullPage:true});
 await shot('1-employer');
 await p.fill('#employer','Walmart'); await p.click('text=Continue');
 await p.fill('#box1','23400'); await p.click('text=Continue'); await shot('2-box1');
 await p.fill('#box2','1800'); await p.click('text=Continue');
 await p.fill('#box3','23400'); await p.fill('#box4','1450.8'); await p.fill('#box5','23400'); await p.fill('#box6','339.3'); await shot('3-medicare'); await p.click('text=Continue');
 await shot('4-ask'); await p.click('text=No, they are empty');
 await shot('5-check'); await p.click('text=Save this W-2');
 await p.waitForSelector('text=Did you have another W-2'); await shot('6-list');
 // second job
 await p.click('text=Yes, add another W-2');
 await p.fill('#employer','Ford Plant'); await p.click('text=Continue');
 await p.fill('#box1','15000'); await p.click('text=Continue'); await p.fill('#box2','900'); await p.click('text=Continue');
 await p.fill('#box3','15000'); await p.fill('#box4','930'); await p.fill('#box5','15000'); await p.fill('#box6','217.5'); await p.click('text=Continue');
 await p.click('text=Yes, something is there'); await p.fill('#box7','0'); await p.click('text=Add a box 12 letter'); await shot('7-other'); await p.click('text=Continue');
 await p.click('text=Save this W-2'); await p.waitForSelector('text=Did you have another W-2');
 await shot('8-list2');
 await p.click("text=No, that's all"); await p.waitForSelector('text=Is there anything else to add?'); await shot('9-more'); console.log('ask-more shown');
 console.log('w2s saved:',state.w2s.map(w=>w.employerName+':'+w.box1Wages).join(', '));
 console.log('estimate text:', await p.locator('.estimate').innerText());
 console.log('errors:',JSON.stringify(errors));
 await b.close(); server.close();
})().catch(e=>{console.error(e);process.exit(1)});
