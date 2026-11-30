// Focused Playwright CLI scenario against the logged-in disposable native Jellyfin page.
// Run with playwright-cli run-code --filename scripts/verify-ui.js. No test framework required.
async (page) => {
 const root=page.locator('#JLMPage'), get=id=>root.locator('#jlm'+id);
 const assert=(condition,message)=>{if(!condition)throw new Error(message);};
 const count=()=>root.locator('input[type=checkbox]:checked').count();
 await get('Reload').waitFor(); await page.waitForFunction(()=>document.querySelector('#jlmStatus')?.textContent.includes('Files loaded'));
 assert(await page.evaluate(()=>!window.isSecureContext&&!navigator.clipboard),'Must exercise a genuinely insecure HTTP origin');
 assert(await page.getByRole('link',{name:'Jellyfin Log Manager',exact:true}).count()===1,'Native sidebar entry');
 assert(await count()===0 && await get('Copy').isDisabled(),'No automatic selection');
 await get('Search').fill('_synthetic-');
 for(const n of [5,10,20]){await root.getByRole('button',{name:'Latest '+n,exact:true}).click();assert(await count()===n,'Latest '+n);}
 await get('All').click();assert(await count()===25,'All filtered files');
 await get('None').click();assert(await count()===0,'Clear selection');
 for(const [type,n] of [['transcode',9],['directstream',8],['server',8],['unknown',0],['other',0]]){
  await get('Type').selectOption(type);assert(await root.locator('input[type=checkbox]').count()===n,'Type '+type);
 }
 await get('Type').selectOption('all');await get('Search').fill('SYNTHETIC-00');
 const first=root.getByRole('checkbox',{name:'FFmpeg.Transcode_synthetic-00.log',exact:true});await first.check();assert(await count()===1,'Individual checkbox');
 await first.uncheck();assert(await count()===0,'Individual deselection');await first.check();
 await get('Search').fill('does-not-match');assert((await get('Counts').innerText()).includes('1 selected (1 hidden)'),'Hidden selection retained');
 await get('Copy').click();await get('Text').waitFor({state:'visible'});
 const copied=await get('Text').inputValue();assert(copied.includes('Synthetic log 0')&&copied.includes('===== BEGIN LOG')&&copied.includes('===== END LOG')&&copied.includes('EXPORT MANIFEST'),'Combined copy with boundaries');
 // The browser's native keyboard path must work even when Clipboard API is unavailable on HTTP.
 await get('Text').press('Control+c');await get('Search').click();await get('Search').press('Control+a');await get('Search').press('Control+v');
 assert((await get('Search').inputValue()).includes('===== BEGIN LOG'),'Manual HTTP clipboard copy/paste');
 await get('CloseText').click();assert(await get('Text').inputValue()==='','Clear copied raw text');
 await get('Reset').click();await get('Search').fill('synthetic-00');
 const downloadPromise=page.waitForEvent('download');await get('Zip').click();const download=await downloadPromise;
 await download.saveAs('work/browser-http-export.zip');assert(await download.failure()===null,'Native browser download over HTTP');
 await page.waitForFunction(()=>document.querySelector('#jlmStatus').textContent.includes('ZIP download completed'));
 await get('From').fill('2099-01-01T00:00');await get('From').dispatchEvent('change');assert(await root.locator('input[type=checkbox]').count()===0,'Modification date filtering');
 await get('Until').fill('2000-01-01T00:00');await get('Until').dispatchEvent('change');assert(await get('FilterError').isVisible()&&await get('Zip').isDisabled(),'Invalid time range');
 await get('Reset').click();
 let requests=0;const onRequest=request=>{if(request.url().endsWith('/LogManager/Files'))requests++;};page.on('request',onRequest);
 await get('Reload').click();await page.waitForFunction(()=>document.querySelector('#jlmStatus').textContent.includes('Files loaded'));
 assert(requests===1,'Exactly one reload handler');assert(await count()===1,'Selection restored by stable references');
 page.off('request',onRequest);
 await page.route('**/LogManager/Files',route=>route.fulfill({status:403,contentType:'application/json',body:'{"code":"test-admin-denied"}'}));
 await get('Reload').click();await page.waitForFunction(()=>document.querySelector('#jlmStatus').textContent.includes('HTTP 403'));
 assert(await count()===1,'Failed reload preserves selection');await page.unroute('**/LogManager/Files');
 await get('Reload').click();await page.waitForFunction(()=>document.querySelector('#jlmStatus').textContent.includes('Files loaded'));
 await get('Search').fill('_synthetic-');await get('Language').selectOption('de');
 assert(await get('Copy').innerText()==='Ausgewählte Protokolle kopieren','German controls');assert((await get('Counts').innerText()).includes('ausgewählt'),'German status');
 await page.screenshot({path:'docs/images/m1-de.png',fullPage:false});
 await get('Language').selectOption('en');assert(await get('Copy').innerText()==='Copy selected logs','English controls');
 await page.screenshot({path:'docs/images/m1-en.png',fullPage:false});
 await page.setViewportSize({width:390,height:844});
 assert(await root.evaluate(el=>el.scrollWidth<=el.clientWidth+1),'Narrow-screen layout does not overflow');
 await page.screenshot({path:'docs/images/m1-mobile.png',fullPage:false});
 await page.setViewportSize({width:1366,height:900});
 await page.getByRole('link',{name:'Protokoll',exact:true}).click();
 await page.getByRole('link',{name:'Jellyfin Log Manager',exact:true}).click();
 await get('Reload').waitFor();await page.waitForFunction(()=>document.querySelector('#jlmStatus')?.textContent.includes('Files loaded'));
 requests=0;page.on('request',onRequest);await get('Reload').click();await page.waitForFunction(()=>document.querySelector('#jlmStatus').textContent.includes('Files loaded'));page.off('request',onRequest);
 assert(requests===1,'Reopening does not duplicate handlers');
 return {nativeJellyfinWeb:'10.11.11',insecureHttp:true,basePath:true,checkboxes:true,latest5_10_20:true,filters:true,hiddenSelection:true,clipboardManualKeyboard:true,zipBrowserDownload:true,reloadRecovery403:true,languages:['en','de'],narrowLayout:true,reopenLifecycle:true};
}
