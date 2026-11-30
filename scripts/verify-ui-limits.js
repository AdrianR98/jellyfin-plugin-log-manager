async (page) => {
 const root=page.locator('#JLMPage'),get=id=>root.locator('#jlm'+id),assert=(ok,message)=>{if(!ok)throw new Error(message);};
 await get('Reload').waitFor();await page.waitForFunction(()=>document.querySelector('#jlmStatus')?.textContent.includes('Files loaded'));
 await get('Search').fill('synthetic-limit-large');await root.getByRole('checkbox',{name:'FFmpeg.Transcode_synthetic-limit-large.log',exact:true}).check();
 assert(await get('Copy').isDisabled()&&await get('Zip').isDisabled(),'HTTP 128 MiB selection must not enter Blob fallback');
 await get('None').click();await get('Search').fill('synthetic-limit-medium');await root.getByRole('checkbox',{name:'log_synthetic-limit-medium.log',exact:true}).check();
 assert(await get('Copy').isDisabled()&&await get('Zip').isEnabled(),'16 MiB allows ZIP but not clipboard');
 const cdp=await page.context().newCDPSession(page);await cdp.send('Network.enable');
 await cdp.send('Network.emulateNetworkConditions',{offline:false,latency:20,downloadThroughput:65536,uploadThroughput:1048576});
 try{
  const response=page.waitForResponse(r=>r.url().endsWith('/LogManager/Exports')&&r.status()===200);
  await get('Zip').click();await response;await get('Cancel').click();
  await page.waitForFunction(()=>document.querySelector('#jlmStatus').textContent==='Operation cancelled.');
  assert(await get('Zip').isEnabled()&&await get('Cancel').isHidden(),'Cancelled streaming export releases UI');
 }finally{await cdp.send('Network.emulateNetworkConditions',{offline:false,latency:0,downloadThroughput:-1,uploadThroughput:-1});await cdp.detach();}
 await get('None').click();await get('Reset').click();
 return {copy8MiBLimit:true,httpBlob64MiBLimit:true,actualInFlightCancellation:true};
}
