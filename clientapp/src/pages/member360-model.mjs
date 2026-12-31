const validCode=s=>typeof s==='string'&&/^[A-Za-z0-9][A-Za-z0-9._-]{0,49}$/.test(s)
const str=v=>typeof v==='string'
const opt=v=>v===null||str(v)
const num=v=>v===null||(typeof v==='number'&&Number.isFinite(v))
const keys=(o,names)=>!!(o&&typeof o==='object'&&!Array.isArray(o)&&Object.keys(o).sort().join('|')===[...names].sort().join('|'))
const scopeValid=s=>!!(keys(s,['mode','orgCode','scopeHash'])&&s.mode==='legacy-verified-read'&&typeof s.orgCode==='string'&&s.orgCode.trim()&&typeof s.scopeHash==='string'&&/^[a-f0-9]{64}$/.test(s.scopeHash))
const memberFields={memberNo:str,memberName:str,memberStatus:opt,regisStatus:opt,cardTypeUse:opt,cardTypeInit:opt,registrationDate:opt,dealerCode:opt,modelName:opt,pointAvail:num,pointTotal:num,pointBlock:num,pointCardRank:num,isFrozen:opt}
const cardFields={cardNo:str,cardStatus:opt,cardTypeUse:opt,cardTypeInit:opt,effDateStart:opt,effDateEnd:opt,pointAvail:num,pointTotal:num,pointBlock:num}
const ledgerFields={autoId:v=>Number.isSafeInteger(v)&&v>0,refNo:str,cardNo:str,dealPointType:str,dealerCode:str,createDTimeUTC:str,pointChTotal:num,amountChTotal:v=>v===null}
const voucherFields={voucherNo:str,voucherStatus:opt,flagActive:opt,pointExpireDate:opt,pointVCRemain:num,pointActualVCRemain:num,pointVCLimit:num}
const roFields={dealSerRONo:str,cardNo:str,dealerCode:str,dealSerROStatus:opt,approvalStatus:opt,createDTimeUTC:str,totalAmountRO:v=>v===null,pointTotal:num}
const record=(o,fields)=>!!(keys(o,Object.keys(fields))&&Object.entries(fields).every(([k,test])=>test(o[k])))
const slice=(o,fields,key)=>!!(keys(o,['items','hasMore','held'])&&o.held===false&&typeof o.hasMore==='boolean'&&Array.isArray(o.items)&&o.items.length<=50&&(!o.hasMore||o.items.length===50)&&o.items.every(row=>record(row,fields)&&String(row[key]).trim())&&new Set(o.items.map(row=>row[key])).size===o.items.length)
export function verifiedMemberSnapshot(data,scope,code){
  return !!(scopeValid(scope)&&validCode(code)&&keys(data,['scopeHash','orgCode','member','cards','ledger','vouchers','repairOrders'])&&data.scopeHash===scope.scopeHash&&data.orgCode===scope.orgCode&&record(data.member,memberFields)&&data.member.memberNo===code&&slice(data.cards,cardFields,'cardNo')&&slice(data.ledger,ledgerFields,'autoId')&&keys(data.vouchers,['items','hasMore','held'])&&data.vouchers.held===true&&data.vouchers.hasMore===false&&Array.isArray(data.vouchers.items)&&data.vouchers.items.length===0&&slice(data.repairOrders,roFields,'dealSerRONo'))
}
export const sameScope=(a,b)=>scopeValid(a)&&scopeValid(b)&&a.orgCode===b.orgCode&&a.scopeHash===b.scopeHash
export { validCode, scopeValid }

// Explicit additive read-only route. Tab choice stays inside the same owner and receipt.
export function summaryOwner(location,code){
 if(!validCode(code)||!location||location.pathname!=='/'||location.search!=='')return null
 const m=/^#\/members\/([A-Za-z0-9][A-Za-z0-9._-]{0,49})\/summary(?:\?tab=(?:profile|points|ro))?$/.exec(location.hash)
 return m&&m[1]===code?'/members/'+code+'/summary':null
}
export const summaryStart=(owner,wall=Date.now(),mono=performance.now())=>({owner,wall,mono})
export function summaryCurrent(view,owner,wall=Date.now(),mono=performance.now()){
 return !!view&&typeof owner==='string'&&view.owner===owner&&wall>=view.wall&&mono>=view.mono&&wall-view.wall<60000&&mono-view.mono<60000
}
