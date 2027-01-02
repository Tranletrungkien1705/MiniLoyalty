import React, { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'
import { api, fmtDate, fmtDateTime, fmtNum } from '../api'
import { Flash, Modal } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'
import './quick-loyalty-workspace.css'
import { LoyaltyPending } from '../components/loyaltyMotion.jsx'

const positiveId = value => Number.isSafeInteger(value) && value > 0 && value <= 2147483647
const knownText = value => typeof value === 'string' && value.trim().length > 0
const optionalText = value => value == null || typeof value === 'string'
const nativeInt = value => Number.isInteger(value) && value >= -2147483648 && value <= 2147483647
const nativeDate = value => typeof value === 'string' && /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})?$/.test(value) && Number.isFinite(Date.parse(value))
const isMember = row => row && positiveId(row.id) && knownText(row.code) && knownText(row.name) && optionalText(row.phone) && optionalText(row.rank) && optionalText(row.rankColor) && nativeInt(row.points) && nativeInt(row.lifetimePoints)
export function exactQuickMembers(value) { return Array.isArray(value) && value.every(isMember) && new Set(value.map(row => row.id)).size === value.length && new Set(value.map(row => row.code)).size === value.length }
const isTransaction = row => row && knownText(row.type) && nativeInt(row.points) && nativeInt(row.balanceAfter) && optionalText(row.note) && optionalText(row.refNo) && nativeDate(row.createdAt)
export function exactQuickMember(value, owner) { return Boolean(isMember(value) && owner && value.id === owner.id && value.code === owner.code && (value.joinedAt == null || nativeDate(value.joinedAt)) && Array.isArray(value.transactions) && value.transactions.length <= 50 && value.transactions.every(isTransaction)) }
const validReward = row => row && positiveId(row.id) && knownText(row.name) && optionalText(row.description) && nativeInt(row.pointCost) && nativeInt(row.stock) && typeof row.isActive === 'boolean'
const validRank = row => row && positiveId(row.id) && knownText(row.name) && optionalText(row.colorHex) && nativeInt(row.minLifetimePoints) && typeof row.discountPercent === 'number' && Number.isFinite(row.discountPercent)
const exactCatalog = (value, validator) => Array.isArray(value) && value.every(validator) && new Set(value.map(row => row.id)).size === value.length
const readOptions = signal => ({ signal, cache: 'no-store', redirect: 'error', _vcRefreshRetried: true })
export function quickOwnerRoute(hash) { return typeof hash === 'string' && hash.startsWith('#/') && hash.slice(1).split('?')[0].replace(/\/+$/, '').toLowerCase() === '/quick-loyalty' }
const currentRoute = () => quickOwnerRoute(window.location.hash) && !document.hidden
const HOLD = 'Chưa đọc được dữ liệu đúng hội viên. Hãy đọc lại.'
const textCount = (status, list) => status === 'ready' ? String(list.length) : '—'
function QuickReadState({ state, empty, retry, label }) {
  if (state === 'ready' && !empty) return null
  return <div className="ql-read-state" role="status" aria-busy={state === 'loading'}>
    {state === 'loading' ? <LoyaltyPending compact announce={false} label={'Đang đọc ' + label + '…'} /> : <span>{state === 'ready' ? 'Không có ' + label + ' phù hợp.' : state === 'draft' ? 'Đã đổi bộ lọc. Bấm Tìm để đọc kết quả mới.' : state === 'held' ? 'Phiên hoặc màn hình đã thay đổi. Hãy đọc lại.' : 'Chưa đọc được ' + label + '. Không dùng dữ liệu trước.'}</span>}
    {state !== 'loading' && state !== 'ready' && state !== 'draft' && <button type="button" className="btn ghost sm" data-suite-action onClick={retry}>Đọc lại</button>}
  </div>
}

export default function QuickLoyaltyPage() {
  const [tab, setTab] = useState('members')
  const [rows, setRows] = useState([])
  const [ranks, setRanks] = useState([])
  const [rewards, setRewards] = useState([])
  const [q, setQ] = useState('')
  const [rankId, setRankId] = useState('')
  const [openOwner, setOpenOwner] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [msg, setMsg] = useState(null)
  const [memberState, setMemberState] = useState('loading')
  const [rankState, setRankState] = useState('loading')
  const [rewardState, setRewardState] = useState('loading')
  const alive = useRef(false), query = useRef({ q: '', rankId: '' })
  const listRequest = useRef({ n: 0, abort: null }), catalogRequest = useRef(0)
  const listOwner = useRef(null), selected = useRef(null), focusReturn = useRef(null)
  const closeMember = useCallback((restore = false) => {
    const target = focusReturn.current; focusReturn.current = null; selected.current = null; setOpenOwner(null)
    if (restore && target?.isConnected) requestAnimationFrame(() => { if (target.isConnected) target.focus({ preventScroll: true }) })
  }, [])
  const invalidateList = useCallback((next, close = true) => {
    listRequest.current.n++; listRequest.current.abort?.abort(); listRequest.current.abort = null
    listOwner.current = null; setRows([]); setMemberState(next); if (close) closeMember(false)
  }, [closeMember])
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }
  const loadMembers = useCallback(async (close = true) => {
    if (!alive.current || !currentRoute()) return
    invalidateList('loading', close)
    const n = listRequest.current.n, abort = new AbortController(), request = { ...query.current }
    listRequest.current.abort = abort
    const current = () => alive.current && currentRoute() && listRequest.current.n === n && !abort.signal.aborted && query.current.q === request.q && query.current.rankId === request.rankId
    try {
      const value = await api.quickMembers(request.q, request.rankId, readOptions(abort.signal))
      if (!current()) return
      if (!exactQuickMembers(value)) throw new Error('Định danh danh sách không hợp lệ.')
      listOwner.current = { n, request, rows: value }; setRows(value); setMemberState('ready')
    } catch { if (current()) { listOwner.current = null; setRows([]); setMemberState('error') } }
  }, [invalidateList])
  const readCatalogs = useCallback(async () => {
    if (!alive.current || !currentRoute()) return
    const n = ++catalogRequest.current
    setRanks([]); setRewards([]); setRankState('loading'); setRewardState('loading')
    const current = () => alive.current && currentRoute() && n === catalogRequest.current
    const read = async (fetchRows, validator, setRows, setState) => {
      try { const value = await fetchRows(); if (current()) { if (!exactCatalog(value, validator)) throw new Error('Danh mục không hợp lệ.'); setRows(value); setState('ready') } }
      catch { if (current()) { setRows([]); setState('error') } }
    }
    await Promise.all([read(api.ranks, validRank, setRanks, setRankState), read(api.rewards, validReward, setRewards, setRewardState)])
  }, [])
  const changeQ = value => { query.current = { ...query.current, q: value }; setQ(value); invalidateList('draft') }
  const changeRank = value => { query.current = { ...query.current, rankId: value }; setRankId(value); invalidateList('loading') }
  const changeTab = value => { closeMember(false); setTab(value) }
  const currentSelection = useCallback(owner => alive.current && currentRoute() && selected.current === owner, [])
  const openMember = (row, target) => {
    const source = listOwner.current
    if (!alive.current || !currentRoute() || !source || source.n !== listRequest.current.n || source.request.q !== query.current.q || source.request.rankId !== query.current.rankId || !source.rows.includes(row) || !isMember(row)) return
    const owner = { id: row.id, code: row.code }; selected.current = owner; focusReturn.current = target; setOpenOwner(owner)
  }
  useLayoutEffect(() => {
    alive.current = true
    const clear = () => { invalidateList('held'); catalogRequest.current++; setRanks([]); setRewards([]); setRankState('held'); setRewardState('held'); setShowCreate(false); setMsg(null) }
    const checkRoute = () => { if (!currentRoute()) clear() }
    const storage = e => { if (e.key == null || e.key === 'ml_user' || e.key.startsWith('vc_')) clear() }
    const restored = e => { if (e.persisted) clear() }
    window.addEventListener('hashchange', checkRoute); window.addEventListener('popstate', checkRoute); window.addEventListener('pagehide', clear); window.addEventListener('pageshow', restored); window.addEventListener('storage', storage); window.addEventListener('vina:auth-changed', clear); document.addEventListener('visibilitychange', checkRoute)
    return () => { alive.current = false; listRequest.current.n++; listRequest.current.abort?.abort(); catalogRequest.current++; listOwner.current = null; selected.current = null; window.removeEventListener('hashchange', checkRoute); window.removeEventListener('popstate', checkRoute); window.removeEventListener('pagehide', clear); window.removeEventListener('pageshow', restored); window.removeEventListener('storage', storage); window.removeEventListener('vina:auth-changed', clear); document.removeEventListener('visibilitychange', checkRoute) }
  }, [invalidateList])
  useEffect(() => { readCatalogs() }, [readCatalogs])
  useEffect(() => { loadMembers() }, [rankId, loadMembers])

  useVinaPageExport({
    label: tab === 'members' ? 'Loyalty Nhanh — Hội viên' : tab === 'rewards' ? 'Loyalty Nhanh — Quà đổi điểm' : 'Loyalty Nhanh — Hạng thẻ',
    onExcel: () => {
      if (tab === 'rewards') {
        return api.exportTableXlsx({
          title: 'DANH MỤC QUÀ ĐỔI ĐIỂM LOYALTY',
          sheetName: 'QuaDoiDiem',
          fileName: 'loyalty-nhanh-qua-doi.xlsx',
          columns: [
            { header: 'Quà đổi', key: 'name', width: 28 },
            { header: 'Mô tả', key: 'description', width: 34 },
            { header: 'Điểm đổi', key: 'pointCost', width: 14, align: 'right' },
            { header: 'Tồn kho', key: 'stock', width: 12, align: 'right' }
          ],
          rows: rewards
        })
      }
      if (tab === 'ranks') {
        return api.exportTableXlsx({
          title: 'CHÍNH SÁCH HẠNG THẺ LOYALTY',
          sheetName: 'HangThe',
          fileName: 'loyalty-nhanh-hang-the.xlsx',
          columns: [
            { header: 'Tên hạng', key: 'name', width: 24 },
            { header: 'Điểm tối thiểu trọn đời', key: 'minLifetimePoints', width: 20, align: 'right' },
            { header: 'Chiết khấu (%)', key: 'discountPercent', width: 16, align: 'right' }
          ],
          rows: ranks
        })
      }
      return api.exportTableXlsx({
        title: 'DANH SÁCH HỘI VIÊN LOYALTY NHANH',
        sheetName: 'HoiVienNhanh',
        fileName: 'loyalty-nhanh-hoi-vien.xlsx',
        columns: [
          { header: 'Mã HV', key: 'code', width: 14 },
          { header: 'Họ tên', key: 'name', width: 26 },
          { header: 'SĐT', key: 'phone', width: 15 },
          { header: 'Hạng', key: 'rank', width: 14 },
          { header: 'Điểm KD', key: 'points', width: 14, align: 'right' },
          { header: 'Trọn đời', key: 'lifetimePoints', width: 14, align: 'right' }
        ],
        rows
      })
    },
    onPdf: () => {
      if (tab === 'rewards') {
        return api.exportTablePdf({
          title: 'DANH MỤC QUÀ ĐỔI ĐIỂM LOYALTY',
          subtitle: `${rewards.length} phần quà`,
          fileName: 'loyalty-nhanh-qua-doi.pdf',
          columns: [
            { header: 'Quà đổi', key: 'name', width: 28 },
            { header: 'Mô tả', key: 'description', width: 32 },
            { header: 'Điểm đổi', key: 'pointCost', width: 14, align: 'right' },
            { header: 'Còn lại', key: 'stock', width: 12, align: 'right' }
          ],
          rows: rewards
        })
      }
      if (tab === 'ranks') {
        return api.exportTablePdf({
          title: 'CHÍNH SÁCH HẠNG THẺ LOYALTY',
          subtitle: `${ranks.length} hạng thẻ`,
          fileName: 'loyalty-nhanh-hang-the.pdf',
          columns: [
            { header: 'Hạng', key: 'name', width: 24 },
            { header: 'Điểm tối thiểu', key: 'minLifetimePoints', width: 22, align: 'right' },
            { header: 'Chiết khấu (%)', key: 'discountPercent', width: 18, align: 'right' }
          ],
          rows: ranks
        })
      }
      return api.exportTablePdf({
        title: 'DANH SÁCH HỘI VIÊN LOYALTY NHANH',
        subtitle: `${rows.length} hội viên`,
        fileName: 'loyalty-nhanh-hoi-vien.pdf',
        columns: [
          { header: 'Mã', key: 'code', width: 14 },
          { header: 'Họ tên', key: 'name', width: 26 },
          { header: 'SĐT', key: 'phone', width: 15 },
          { header: 'Hạng', key: 'rank', width: 14 },
          { header: 'Điểm KD', key: 'points', width: 14, align: 'right' }
        ],
        rows
      })
    }
  }, [tab, rows, rewards, ranks])

  return (
    <div className="card quick-loyalty-workspace">
      <div className="card-header ql-head">
        <div>
          <div className="ql-kicker">Phục vụ hội viên</div>
          <h1 className="card-title">Loyalty Cơ bản &amp; Đổi quà</h1>
          <div className="muted">Tìm đúng hội viên trước khi xem điểm, tích điểm hoặc đổi quà.</div>
        </div>
        <div className="row">
          <button type="button" className="btn sm" onClick={() => setShowCreate(true)}>+ Thêm hội viên nhanh</button>
        </div>
      </div>

      <nav className="tabs ql-tabs" aria-label="Nghiệp vụ Loyalty nhanh">
        <button type="button" className={`tab-btn ${tab === 'members' ? 'active' : ''}`} aria-pressed={tab === 'members'} data-suite-action onClick={() => changeTab('members')}>Hội viên <span>{textCount(memberState, rows)}</span></button>
        <button type="button" className={`tab-btn ${tab === 'rewards' ? 'active' : ''}`} aria-pressed={tab === 'rewards'} data-suite-action onClick={() => changeTab('rewards')}>Quà đổi <span>{textCount(rewardState, rewards)}</span></button>
        <button type="button" className={`tab-btn ${tab === 'ranks' ? 'active' : ''}`} aria-pressed={tab === 'ranks'} data-suite-action onClick={() => changeTab('ranks')}>Hạng thẻ <span>{textCount(rankState, ranks)}</span></button>
      </nav>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {tab === 'members' && (
        <>
          <div className="filter-bar ql-filter">
            <div className="f-item">
              <label htmlFor="ql-rank">Hạng thẻ</label>
              <select id="ql-rank" value={rankId} onChange={e => changeRank(e.target.value)} disabled={rankState !== 'ready'}>
                <option value="">Tất cả</option>
                {ranks.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
              </select>
            </div>
            <div className="f-item ql-search"><label htmlFor="ql-search">Tên / Mã hội viên / SĐT</label><input id="ql-search" value={q} onChange={e => changeQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && loadMembers()} placeholder="Nhập để tìm hội viên" /></div>
            <button type="button" className="btn sm" data-suite-action onClick={() => loadMembers()}>Tìm</button>
          </div>
          {rankState !== 'ready' && rankState !== 'loading' && <div className="ql-rank-hold"><span>Chưa đọc được danh mục hạng thẻ.</span><button type="button" className="btn ghost sm" data-suite-action onClick={readCatalogs}>Đọc lại danh mục</button></div>}
          <QuickReadState state={memberState} empty={!rows.length} retry={() => loadMembers()} label="hội viên" />
          {memberState === 'ready' && rows.length > 0 && <div className="table-wrap ql-table ql-member-table" tabIndex={0} aria-label="Danh sách hội viên đã đọc">
            <table data-no-row-detail="true">
              <thead><tr><th scope="col">Mã</th><th scope="col">Họ tên</th><th scope="col">SĐT</th><th scope="col">Hạng</th><th scope="col" className="right">Điểm KD</th><th scope="col" className="right">Trọn đời</th><th scope="col" className="ql-action-heading">Chi tiết</th></tr></thead>
              <tbody>
                {rows.map(m => (
                  <tr key={m.id} className="clickable" onClick={e => openMember(m, e.currentTarget.querySelector('button'))}>
                    <td className="mono ql-member-code" data-label="Mã hội viên">{m.code}</td><td className="ql-member-name" data-label="Họ tên"><b>{m.name}</b></td><td data-label="SĐT">{m.phone || '—'}</td>
                    <td data-label="Hạng"><span className="badge" style={{ background: m.rankColor || '#94a3b8', color: '#fff' }}>{m.rank ?? '—'}</span></td>
                    <td data-label="Điểm KD" className="right"><b>{fmtNum(m.points)}</b></td><td data-label="Trọn đời" className="right muted">{fmtNum(m.lifetimePoints)}</td><td className="ql-action"><button type="button" className="btn ghost sm" data-suite-action aria-label={'Xem hội viên ' + m.code} onClick={e => { e.stopPropagation(); openMember(m, e.currentTarget) }}>Xem hồ sơ</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>}
        </>
      )}

      {tab === 'rewards' && (
        <>
        <QuickReadState state={rewardState} empty={!rewards.length} retry={readCatalogs} label="quà đổi" />
        {rewardState === 'ready' && rewards.length > 0 && <div className="table-wrap ql-table" tabIndex={0} aria-label="Danh mục quà đổi">
          <table>
            <thead><tr><th>Quà đổi</th><th>Mô tả</th><th className="right">Điểm đổi</th><th className="right">Còn lại</th><th>TT</th></tr></thead>
            <tbody>
              {rewards.map(r => (
                <tr key={r.id}><td><b>{r.name}</b></td><td className="muted">{r.description || '—'}</td><td className="right">{fmtNum(r.pointCost)}</td><td className="right">{r.stock}</td>
                  <td><span className={`badge ${r.isActive ? 'success' : 'dark'}`}>{r.isActive ? 'Đang mở' : 'Ngưng'}</span></td></tr>
              ))}
            </tbody>
          </table>
        </div>}
        </>
      )}

      {tab === 'ranks' && (
        <>
        <QuickReadState state={rankState} empty={!ranks.length} retry={readCatalogs} label="hạng thẻ" />
        {rankState === 'ready' && ranks.length > 0 && <div className="table-wrap ql-table" tabIndex={0} aria-label="Danh mục hạng thẻ">
          <table>
            <thead><tr><th>Hạng</th><th className="right">Điểm tối thiểu (trọn đời)</th><th className="right">Chiết khấu</th></tr></thead>
            <tbody>
              {ranks.map(r => (
                <tr key={r.id}><td><span className="badge" style={{ background: r.colorHex, color: '#fff' }}>{r.name}</span></td>
                  <td className="right">{fmtNum(r.minLifetimePoints)}</td><td className="right">{r.discountPercent}%</td></tr>
              ))}
            </tbody>
          </table>
        </div>}
        </>
      )}

      {openOwner && <QuickMemberDetail key={JSON.stringify([openOwner.id, openOwner.code])} owner={openOwner} currentOwner={currentSelection} onClose={() => closeMember(true)} onChanged={() => loadMembers(false)} />}
      {showCreate && <QuickMemberForm onClose={() => setShowCreate(false)} onSaved={() => { setShowCreate(false); flash(true, 'Đã thêm hội viên!'); loadMembers() }} />}
    </div>
  )
}

function QuickMemberDetail({ owner, currentOwner, onClose, onChanged }) {
  const { id } = owner
  const [m, setM] = useState(null)
  const [rewards, setRewards] = useState([])
  const [amount, setAmount] = useState('')
  const [points, setPoints] = useState('')
  const [msg, setMsg] = useState(null)

  const [readState, setReadState] = useState('loading')
  const [rewardState, setRewardState] = useState('loading')
  const detailRequest = useRef({ n:0, abort:null }), rewardRequest = useRef(0), active = useRef(false), accepted = useRef(null), body = useRef(null)
  const current = useCallback(() => active.current && currentOwner(owner), [currentOwner, owner])
  const canAct = () => current() && accepted.current === m && exactQuickMember(m, owner)
  const load = useCallback(async () => {
    if (!current()) return
    accepted.current = null; setM(null); setReadState('loading'); detailRequest.current.abort?.abort()
    const n = ++detailRequest.current.n, abort = new AbortController(); detailRequest.current.abort = abort
    const owns = () => current() && n === detailRequest.current.n && !abort.signal.aborted
    try {
      const value = await api.quickMemberGet(id, readOptions(abort.signal))
      if (!owns()) return
      if (!exactQuickMember(value, owner)) throw new Error(HOLD)
      accepted.current = value; setM(value); setReadState('ready')
    } catch { if (owns()) { accepted.current = null; setM(null); setReadState('error') } }
  }, [current, id, owner])
  const loadRewards = useCallback(async () => {
    if (!current()) return
    const n = ++rewardRequest.current; setRewards([]); setRewardState('loading')
    try { const rows = await api.rewards(); if (current() && n === rewardRequest.current) { if (!exactCatalog(rows, validReward)) throw new Error('Danh mục không hợp lệ.'); setRewards(rows.filter(x => x.isActive)); setRewardState('ready') } }
    catch { if (current() && n === rewardRequest.current) { setRewards([]); setRewardState('error') } }
  }, [current])
  useLayoutEffect(() => {
    active.current = true; load(); loadRewards()
    return () => { active.current = false; accepted.current = null; detailRequest.current.n++; detailRequest.current.abort?.abort(); rewardRequest.current++ }
  }, [load, loadRewards])
  useLayoutEffect(() => {
    const modal = body.current?.closest('.modal-bg'), close = modal?.querySelector('.modal-head button')
    if (close && !modal.contains(document.activeElement)) close.focus({ preventScroll: true })
  }, [readState])


  const earnPurchase = async () => {
    if (!canAct()) return
    try { const r = await api.quickMemberEarn(id, { amount: Number(amount) }); setMsg({ ok: true, text: `+${r.points} điểm` }); setAmount(''); load(); onChanged() }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  const earnManual = async () => {
    if (!canAct()) return
    try { const r = await api.quickMemberEarn(id, { points: Number(points), note: 'Điều chỉnh SPA' }); setMsg({ ok: true, text: `${r.points >= 0 ? '+' : ''}${r.points} điểm` }); setPoints(''); load(); onChanged() }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  const redeem = async (rid) => {
    if (!canAct() || rewardState !== 'ready' || !rewards.some(row => row.id === rid)) return
    try { const r = await api.quickMemberRedeem(id, rid); setMsg({ ok: true, text: r.msg }); load(); onChanged() }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  if (!m || !canAct()) return <Modal title={'Hội viên ' + owner.code} onClose={onClose}><div ref={body} className="ql-detail-body"><QuickReadState state={readState === 'ready' ? 'held' : readState} empty={false} retry={load} label="hồ sơ hội viên" /></div></Modal>
  return (
    <Modal title={`${m.name} (${m.code})`} size="wide" onClose={onClose}>
      <div ref={body} className="ql-detail-body" data-no-row-detail="true">
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="ql-member-info">
        <div className="ql-member-stats"><div><small>Điểm khả dụng đã ghi</small><strong>{fmtNum(m.points)}</strong></div><div><small>Điểm trọn đời đã ghi</small><strong>{fmtNum(m.lifetimePoints)}</strong></div></div>
        <span className="badge" style={{ background: m.rankColor || '#94a3b8', color: '#fff' }}>{m.rank ?? '—'}</span>
        <span className="muted">SĐT: {m.phone || '—'} · Tham gia: {fmtDate(m.joinedAt)}</span>
        <div className="sp" />
        <button type="button" className="btn ghost xs" onClick={() => { if (canAct()) api.exportMemberCardPdf(m.id).catch(e => setMsg({ ok: false, text: e.message })) }}>In / Tải PDF Sao kê</button>
      </div>
      <div className="form-grid ql-point-actions">
        <div><label htmlFor="ql-amount">Tích điểm từ giá trị mua (đ)</label><div className="picker-box"><input id="ql-amount" type="number" value={amount} onChange={e => setAmount(e.target.value)} /><button type="button" className="btn sm" onClick={earnPurchase} disabled={!amount}>Tích điểm</button></div></div>
        <div><label htmlFor="ql-points">Điều chỉnh thủ công</label><div className="picker-box"><input id="ql-points" type="number" value={points} onChange={e => setPoints(e.target.value)} /><button type="button" className="btn ghost sm" onClick={earnManual} disabled={!points}>Điều chỉnh</button></div></div>
      </div>
      <section className="ql-wallet-section" aria-labelledby="ql-rewards-title">
        <div className="ql-wallet-heading">
          <div><h3 id="ql-rewards-title">Đổi quà</h3><p>Số liệu quà theo lần đọc gần nhất, chưa giữ quà.</p></div>
          <div className="ql-wallet-balance"><span>Điểm khả dụng đã ghi</span><strong>{fmtNum(m.points)}</strong></div>
        </div>
        <QuickReadState state={rewardState} empty={!rewards.length} retry={loadRewards} label="quà đổi đang mở" />
        {rewardState === 'ready' && rewards.length > 0 && <div className="table-wrap ql-table ql-wallet-table ql-rewards-ledger" tabIndex={0} aria-label="Danh sách quà đổi đang mở">
          <table data-no-row-detail="true">
            <thead><tr><th scope="col">Quà đổi</th><th scope="col">Điểm đổi</th><th scope="col">Số quà còn</th><th scope="col">Theo số liệu đã đọc</th><th scope="col">Thao tác</th></tr></thead>
            <tbody>{rewards.map(rw => {
              const reason = rw.stock < 0 || rw.pointCost < 0 ? 'Số liệu quà cần kiểm tra' : rw.stock === 0 ? 'Hết quà theo số đã đọc' : m.points < rw.pointCost ? 'Chưa đủ điểm theo số đã đọc' : 'Đủ điểm theo số đã đọc'
              return <tr key={rw.id} data-ql-reward={rw.id}>
                <th scope="row" className="ql-wallet-name">{rw.name}</th>
                <td data-label="Điểm đổi" className="ql-wallet-number">{fmtNum(rw.pointCost)}</td>
                <td data-label="Số quà còn" className="ql-wallet-number">{fmtNum(rw.stock)}</td>
                <td data-label="Theo số liệu đã đọc" className="ql-wallet-reason"><span id={'ql-reward-state-' + rw.id}>{reason}</span></td>
                <td className="ql-wallet-action"><button type="button" className="btn xs ql-reward-cta" data-suite-action aria-label={'Đổi ' + rw.name} aria-describedby={'ql-reward-state-' + rw.id} disabled={m.points < rw.pointCost || rw.stock <= 0} onClick={() => redeem(rw.id)}>Đổi</button></td>
              </tr>
            })}</tbody>
          </table>
        </div>}
      </section>
      <section className="ql-wallet-section" aria-labelledby="ql-history-title">
        <div className="ql-wallet-heading ql-wallet-history-heading"><div><h3 id="ql-history-title">Lịch sử điểm gần nhất</h3><p>Tối đa 50 giao dịch đã ghi.</p></div></div>
        {m.transactions.length === 0 && <div className="ql-read-state" role="status">Nguồn chưa trả về giao dịch điểm.</div>}
        {m.transactions.length > 0 && <div className="table-wrap ql-table ql-wallet-table ql-history-ledger" tabIndex={0} aria-label="Lịch sử điểm đã ghi">
          <table data-no-row-detail="true">
            <thead><tr><th scope="col">Loại giao dịch</th><th scope="col">Nội dung / tham chiếu</th><th scope="col">Điểm biến động</th><th scope="col">Số dư sau GD</th><th scope="col">Thời gian</th></tr></thead>
            <tbody>{m.transactions.map((t, i) => <tr key={i}>
              <th scope="row" className="ql-wallet-name">{t.type}</th>
              <td data-label="Nội dung / tham chiếu" className="ql-wallet-note">{t.note || t.refNo || '—'}</td>
              <td data-label="Điểm biến động" className="ql-wallet-number">{t.points >= 0 ? '+' : ''}{fmtNum(t.points)}</td>
              <td data-label="Số dư sau GD" className="ql-wallet-number">{fmtNum(t.balanceAfter)}</td>
              <td data-label="Thời gian" className="ql-wallet-time">{fmtDateTime(t.createdAt)}</td>
            </tr>)}</tbody>
          </table>
        </div>}
      </section>
      </div>
    </Modal>
  )
}

function QuickMemberForm({ onClose, onSaved }) {
  const [f, setF] = useState({ name: '', phone: '', email: '', dob: '' })
  const [err, setErr] = useState('')
  const submit = async (e) => {
    e.preventDefault(); setErr('')
    try { await api.quickMemberCreate({ ...f, dob: f.dob || null }); onSaved() }
    catch (ex) { setErr(ex.message) }
  }
  return (
    <Modal title="Thêm hội viên nhanh" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="qm-form" className="btn">Lưu</button></>}>
      <form id="qm-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Tên *</label><input value={f.name} onChange={e => setF({ ...f, name: e.target.value })} required /></div>
          <div><label>SĐT</label><input value={f.phone} onChange={e => setF({ ...f, phone: e.target.value })} /></div>
          <div><label>Email</label><input value={f.email} onChange={e => setF({ ...f, email: e.target.value })} /></div>
          <div><label>Ngày sinh</label><input type="date" value={f.dob} onChange={e => setF({ ...f, dob: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}
