import React, { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'
import { validCode, scopeValid, sameScope, verifiedMemberSnapshot, summaryOwner, summaryStart, summaryCurrent } from './member360-model.mjs'
import './member360-workspace.css'
import { useLoyaltyReadMotion } from '../components/loyaltyMotion.jsx'

const BASE='/api/v1/member360-workspace'
const TABS=[['profile','Hồ sơ & thẻ'],['points','Sổ điểm & voucher'],['ro','Báo giá / RO']]
const HOLD='Chưa xác minh tài khoản hoặc tổ chức của sổ hội viên. Nhờ quản trị viên đối chiếu; không mở dữ liệu hoặc ghi khi chưa rõ phạm vi.'
const text=v=>typeof v==='string'&&v.trim()?v:'Chưa xác định'
const amount=v=>typeof v==='number'&&Number.isFinite(v)?new Intl.NumberFormat('vi-VN',{maximumFractionDigits:20}).format(v):'Chưa xác định'
const statusLabel=(v,map)=>typeof v==='string'&&v.trim()?(map[v.toUpperCase()]||v):'Chưa xác định'
const regis={PENDING:'Chờ duyệt',APPROVE1:'Đã duyệt đại lý',APPROVE2:'Đã duyệt HTV',FINISH:'Đã hoàn tất',CANCEL:'Đã hủy'}
const memberState={PENDING:'Chờ duyệt',APPROVE:'Đã duyệt',CANCEL:'Đã hủy'}
const voucherState={AVAILABLE:'Còn hiệu lực theo sổ',USED:'Đã sử dụng',EXPIRED:'Đã hết hạn',REVOKED:'Đã thu hồi'}
async function get(path,signal,scopeHash){
  const headers=scopeHash?{'X-MiniLoyalty-Member360-Scope':scopeHash}:{}
  const response=await fetch(BASE+path,{credentials:'same-origin',cache:'no-store',redirect:'error',signal,headers,_vcRefreshRetried:true})
  if(!response.ok){const error=new Error(response.status===404?'Không xác nhận được mã hội viên trong tổ chức đang chọn.':response.status===401||response.status===403||response.status===409?HOLD:'Chưa tải được hồ sơ. Thử xác minh lại.');error.status=response.status;throw error}
  if(!/\bno-store\b/i.test(response.headers.get('cache-control')||''))throw new Error(HOLD)
  return response.json()
}

function Metric({label,value,unit='điểm'}){
  return <div className="m360-metric"><span>{label}</span><strong>{amount(value)}</strong>{typeof value==='number'&&<small>{unit}</small>}</div>
}
function Detail({fields}){
  return <dl className="m360-details">{fields.map(([label,value])=><div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}</dl>
}
function SliceLabel({data,unit}){
  return <p className="m360-slice-caption" role="status">{data.hasMore?'Hiển thị 50 bản ghi mới nhất; còn dữ liệu.':data.items.length?data.items.length+' '+unit+' nhận được trong phạm vi.':'Không có bản ghi trong phạm vi đã xác minh.'}</p>
}
function LedgerTable({caption,data,cols,keyName,unit}){
  return <section className="m360-section"><div className="m360-section-heading"><h3>{caption}</h3><SliceLabel data={data} unit={unit}/></div>
    {data.items.length>0&&<div className="m360-table-holder" tabIndex={0} aria-label={caption}><table className="m360-table" data-no-row-detail="true"><thead><tr>{cols.map(([label])=><th scope="col" key={label}>{label}</th>)}</tr></thead><tbody>{data.items.map(row=><tr key={row[keyName]}>{cols.map(([label,render])=><td data-label={label} key={label}><span className="m360-mobile-label">{label}</span><span>{render(row)}</span></td>)}</tr>)}</tbody></table></div>}
  </section>
}
function PendingNote({title,children}){
  return <div className="m360-hold-note"><strong>{title}</strong><p>{children}</p></div>
}
function Profile({data,selected,setSelected}){
  const m=data.member,card=data.cards.items.find(c=>c.cardNo===selected)
  return <>
    <section className="m360-section"><div className="m360-section-heading"><h3>Thông tin hiện có</h3><p>Đúng hồ sơ trong sổ hội viên CRD</p></div>
      <Detail fields={[[ 'Mã hội viên',m.memberNo],['Đại lý đăng ký',text(m.dealerCode)],['Hạng sử dụng',text(m.cardTypeUse)],['Hạng thực',text(m.cardTypeInit)],['Đăng ký',text(m.registrationDate)],['Mẫu xe',text(m.modelName)],['Trạng thái hội viên',statusLabel(m.memberStatus,memberState)],['Duyệt đăng ký',statusLabel(m.regisStatus,regis)],['Đóng băng điểm',m.isFrozen==='1'?'Có':m.isFrozen==='0'?'Không':'Chưa xác định']]}/>
    </section>
    <section className="m360-section"><div className="m360-section-heading"><h3>Kỳ thẻ / thẻ hội viên</h3><SliceLabel data={data.cards} unit="thẻ"/></div>
      {data.cards.items.length>0&&<div className="m360-card-grid"><div className="m360-card-list" role="group" aria-label="Chọn đúng thẻ">
        {data.cards.items.map(c=><button key={c.cardNo} type="button" className="m360-card-option" aria-pressed={selected===c.cardNo} onClick={()=>setSelected(c.cardNo)}><span><strong>{c.cardNo}</strong><small>{statusLabel(c.cardStatus,memberState)}</small></span><span aria-hidden="true">{selected===c.cardNo?'●':'○'}</span></button>)}
      </div><div className="m360-card-detail" aria-live="polite">
        {card?<div className="m360-selected" key={card.cardNo}><p className="m360-overline">Thẻ đã chọn</p><h4>{card.cardNo}</h4><strong>{amount(card.pointAvail)} {typeof card.pointAvail==='number'?'điểm':''}</strong><p>Điểm khả dụng của thẻ</p><Detail fields={[[ 'Hạng sử dụng',text(card.cardTypeUse)],['Hạng thực',text(card.cardTypeInit)],['Hiệu lực từ',text(card.effDateStart)],['Đến ngày',text(card.effDateEnd)],['Điểm kỳ',amount(card.pointTotal)],['Điểm phong tỏa',amount(card.pointBlock)]]}/></div>:<div className="m360-neutral"><strong>Chọn một mã thẻ</strong><p>Không tự chọn thẻ đầu hoặc suy ra thẻ đang dùng khi có nhiều kỳ.</p></div>}
      </div></div>}
    </section>
    <PendingNote title="Chế độ đọc tóm tắt">Không thực hiện sửa, duyệt hoặc kích hoạt tại bản tóm tắt. Các thao tác hồ sơ hiện có vẫn nằm ở màn hình nghiệp vụ gốc.</PendingNote>
  </>
}
function Points({data}){
  return <>
    <div className="m360-points-ledger"><LedgerTable caption="Biến động điểm theo sổ" data={data.ledger} keyName="autoId" unit="giao dịch" cols={[[ 'Mã GD',r=>text(r.refNo)],['Mã thẻ',r=>r.cardNo?text(r.cardNo):'Chưa xác minh thẻ thuộc hội viên/tổ chức'],['Loại GD',r=>text(r.dealPointType)],['Điểm biến động',r=>amount(r.pointChTotal)],['Tiền biến động',()=> 'Tạm giữ'],['Đại lý',r=>text(r.dealerCode)],['Thời gian UTC',r=>text(r.createDTimeUTC)]]}/></div>
    <PendingNote title="Voucher đang tạm giữ">NetworkID và mã hội viên hiện tại chưa chứng minh được tổ chức gốc sau các thao tác gộp hội viên. Không hiển thị mã có thể quy đổi hoặc số dư chưa xác minh; không kết luận không có voucher.</PendingNote>
    <PendingNote title="Chưa xác minh các phần tính toán bổ sung">Số tiền, FIFO, lịch sử xét hạng, chính sách ưu đãi và chi tiết voucher chưa có quyền/nguồn đã xác minh trong bản tóm tắt. Không hiển thị số 0 thay cho dữ liệu chưa xác minh. Điều chỉnh điểm và cấp voucher chuyển nhân viên.</PendingNote>
  </>
}
function RepairOrders({data}){
  return <>
    <LedgerTable caption="Báo giá / RO của hội viên" data={data.repairOrders} keyName="dealSerRONo" unit="RO" cols={[[ 'Mã RO',r=>text(r.dealSerRONo)],['Mã thẻ',r=>r.cardNo?text(r.cardNo):'Chưa xác minh thẻ thuộc hội viên/tổ chức'],['Đại lý',r=>text(r.dealerCode)],['Giá trị RO',()=> 'Tạm giữ'],['Điểm sổ RO',r=>amount(r.pointTotal)],['Trạng thái',r=>text(r.dealSerROStatus)],['Trạng thái quyết toán',r=>text(r.approvalStatus)],['Thời gian UTC',r=>text(r.createDTimeUTC)]]}/>
    <PendingNote title="Lượt dịch vụ, chiết khấu và ghi mới đang tạm giữ">Nguồn liên kết và quyền chưa được xác minh ở màn này. Không tạo RO mới từ đại lý hoặc số thẻ mặc định.</PendingNote>
  </>
}

function Member360Workspace({code}){
  const micro=useLoyaltyReadMotion()
  useVinaPageExport(null)
  const [sp,setSp]=useSearchParams()
  const tab=TABS.some(([id])=>id===sp.get('tab'))?sp.get('tab'):'profile'
  const [selected,setSelected]=useState('')
  const [state,setState]=useState({status:'loading',data:null,message:''})
  const request=useRef({n:0,abort:null,view:null})
  const owner=()=>summaryOwner(window.location,code)
  const clear=useCallback((status='loading',message='')=>{
    request.current.abort?.abort();request.current={n:request.current.n+1,abort:null,view:null}
    setSelected('');setState({status,data:null,message})
  },[])
  const load=useCallback(async()=>{
    clear()
    if(!validCode(code)||!owner()||document.visibilityState==='hidden'){setState({status:'held',data:null,message:'Cần đúng đường dẫn tóm tắt và mã hội viên chính xác.'});return}
    const abort=new AbortController(), n=request.current.n
    request.current.abort=abort
    const view=summaryStart(owner());request.current.view=view
    const current=()=>!abort.signal.aborted&&request.current.n===n&&document.visibilityState!=='hidden'&&summaryCurrent(view,owner())
    try{
      const scope=await get('/context',abort.signal)
      if(!scopeValid(scope))throw new Error(HOLD)
      if(!current())return
      const data=await get('/members/'+encodeURIComponent(code),abort.signal,scope.scopeHash)
      if(!verifiedMemberSnapshot(data,scope,code))throw new Error('Nguồn hồ sơ không đúng cấu trúc hoặc mã; chưa xác nhận dữ liệu.')
      if(!current())return
      const after=await get('/context',abort.signal)
      if(!sameScope(scope,after))throw new Error(HOLD)
      if(current())setState({status:'ready',data,message:''})
    }catch(e){if(current())setState({status:e.status===404||[401,403,409].includes(e.status)?'held':'error',data:null,message:e.message||HOLD})}
  },[code,clear])
  useEffect(()=>{
    load()
    const onAuth=()=>{clear('held',HOLD)}
    const onVisible=()=>{if(document.visibilityState==='hidden')clear('held','Hồ sơ đã ẩn vì cửa sổ không hoạt động.')}
    const check=()=>{if(request.current.view&&!summaryCurrent(request.current.view,owner()))clear('held','Hồ sơ hết thời hạn xem hoặc đường dẫn thay đổi. Xác minh lại để tiếp tục.')}
    const onRestore=e=>{if(e.persisted)onAuth()}
    const timer=window.setInterval(check,500)
    window.addEventListener('hashchange',check);window.addEventListener('popstate',check);window.addEventListener('focus',check);window.addEventListener('pageshow',onRestore)
    const onStorage=e=>{if(e.key===null||e.key==='ml_user'||e.key?.startsWith('vc_'))onAuth()}
    window.addEventListener('vina:auth-changed',onAuth);window.addEventListener('storage',onStorage);window.addEventListener('pagehide',onAuth)
    document.addEventListener('visibilitychange',onVisible)
    return()=>{request.current.abort?.abort();request.current.n++;clearInterval(timer);window.removeEventListener('hashchange',check);window.removeEventListener('popstate',check);window.removeEventListener('focus',check);window.removeEventListener('pageshow',onRestore);window.removeEventListener('vina:auth-changed',onAuth);window.removeEventListener('storage',onStorage);window.removeEventListener('pagehide',onAuth);document.removeEventListener('visibilitychange',onVisible)}
  },[load,clear])
  const active=()=>document.visibilityState!=='hidden'&&summaryCurrent(request.current.view,owner())
  const data=state.status==='ready'&&state.data?.member.memberNo===code&&active()?state.data:null
  const selectCard=value=>{if(active())setSelected(value)}
  const switchTab=id=>{if(!active())return;const next=new URLSearchParams();next.set('tab',id);setSp(next,{replace:true})}
  const onTabKey=(e,index)=>{
    if(!['ArrowRight','ArrowLeft','Home','End'].includes(e.key))return
    e.preventDefault()
    const i=e.key==='Home'?0:e.key==='End'?TABS.length-1:(index+(e.key==='ArrowRight'?1:TABS.length-1))%TABS.length
    switchTab(TABS[i][0]);document.getElementById('m360-tab-'+TABS[i][0])?.focus({preventScroll:true})
  }
  const moveTabPointer=e=>{
    if(e.pointerType!=='mouse')return
    const button=e.target.closest('button')
    if(!button||!e.currentTarget.contains(button))return
    const b=button.getBoundingClientRect()
    button.style.setProperty('--m360-x',(e.clientX-b.left)+'px')
    button.style.setProperty('--m360-y',(e.clientY-b.top)+'px')
  }
  return <main className="m360" data-m360-tab={tab} data-ml-micro={micro} data-no-row-detail="true" aria-labelledby="m360-title">
    <header className="m360-header"><div><Link to="/crd-members" className="m360-back">← Danh sách hội viên</Link><h1 id="m360-title">Tóm tắt hội viên</h1><p>Mã đang mở: <strong>{validCode(code)?code:'Chưa xác định'}</strong> · Chỉ đọc hồ sơ đã xác minh</p>{data&&validCode(code)&&<Link to={'/members/'+encodeURIComponent(code)} className="m360-back">Mở hồ sơ nghiệp vụ gốc →</Link>}</div><button type="button" className="m360-refresh" onClick={load} disabled={state.status==='loading'}>{state.status==='loading'?'Đang xác minh…':'Xác minh & tải lại'}</button></header>
    <div className="m360-stage" aria-busy={state.status==='loading'}>
      {data?<>
        <section className="m360-overview"><div className="m360-identity"><div className="m360-identity-code">{data.member.memberNo}</div><h2>{text(data.member.memberName)}</h2><div className="m360-id-row"><span>{statusLabel(data.member.memberStatus,memberState)}</span><span>Hạng {text(data.member.cardTypeUse)}</span></div><p>Tổ chức sổ: <strong>{data.orgCode}</strong></p></div>
          <div className="m360-point-strip"><Metric label="Điểm khả dụng" value={data.member.pointAvail}/><Metric label="Điểm giao dịch kỳ" value={data.member.pointTotal}/><Metric label="Điểm phong tỏa" value={data.member.pointBlock}/><Metric label="Điểm xét hạng" value={data.member.pointCardRank}/></div>
        </section>
        <nav className="m360-tabs" role="tablist" aria-label="Chi tiết hội viên" onPointerMove={tab==='points'&&micro==='on'?moveTabPointer:undefined}>{TABS.map(([id,label],i)=><button key={id} role="tab" id={'m360-tab-'+id} aria-selected={tab===id} aria-controls="m360-panel" tabIndex={tab===id?0:-1} onKeyDown={e=>onTabKey(e,i)} onClick={()=>switchTab(id)}>{label}</button>)}</nav>
        <div className="m360-panel" role="tabpanel" id="m360-panel" aria-labelledby={'m360-tab-'+tab} tabIndex={0}>
          {tab==='profile'?<Profile data={data} selected={selected} setSelected={selectCard}/>:tab==='points'?<Points data={data}/>:<RepairOrders data={data}/>}
        </div>
      </>:<section className="m360-pending" aria-live="polite" role={state.status==='error'||state.status==='held'?'alert':'status'}>
        {state.status==='loading'?<><div className="m360-loading" aria-hidden="true"><i/></div><h2>Đang kiểm tra tài khoản và mã hội viên</h2><p>Không hiển thị hồ sơ trước hoặc số điểm giả trong khi tải.</p></>:<><h2>{state.status==='held'?'Chưa được mở hồ sơ':'Chưa xác nhận dữ liệu'}</h2><p>{state.message}</p><p>Không thực hiện bất kỳ thao tác ghi hoặc xuất tệp nào.</p></>}
      </section>}
    </div>
    <div className="m360-footnote">Không gửi ghi dữ liệu, tạo voucher, sửa hồ sơ hoặc xuất sổ ở màn này khi liên kết sổ và quyền chưa được xác minh. Các màn nghiệp vụ cũ ngoài phạm vi này chưa được kiểm định.</div>
  </main>
}

export default function Member360SummaryPage(){
  const {memberNo}=useParams()
  return <Member360Workspace key={memberNo||''} code={memberNo||''}/>
}
