import React, { useEffect, useState } from 'react'
import { api, fmtDate, fmtDateTime, fmtNum } from '../api'
import { Flash, Modal } from '../components/UiKit'

export default function QuickLoyaltyPage() {
  const [tab, setTab] = useState('members')
  const [rows, setRows] = useState([])
  const [ranks, setRanks] = useState([])
  const [rewards, setRewards] = useState([])
  const [q, setQ] = useState('')
  const [rankId, setRankId] = useState('')
  const [openId, setOpenId] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }
  const loadMembers = () => api.quickMembers(q, rankId).then(setRows).catch(e => flash(false, e.message))

  useEffect(() => {
    api.ranks().then(setRanks).catch(() => {})
    api.rewards().then(setRewards).catch(() => {})
  }, [])
  useEffect(() => { loadMembers() }, [rankId])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h1 className="card-title">Loyalty Cơ bản &amp; Đổi quà <span className="pill">Hội viên · Quà tặng · Hạng thẻ</span></h1>
          <div className="muted">Tích / đổi điểm nhanh và xếp hạng tự động theo giá trị giao dịch</div>
        </div>
        <div className="row">
          <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyXlsx().catch(e => flash(false, e.message))}>Xuất Excel (.xlsx)</button>
          <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyPdf().catch(e => flash(false, e.message))}>In / Tải PDF</button>
          <button type="button" className="btn sm" onClick={() => setShowCreate(true)}>+ Thêm hội viên nhanh</button>
        </div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'members' ? 'active' : ''}`} onClick={() => setTab('members')}>Hội viên ({rows.length})</button>
        <button type="button" className={`tab-btn ${tab === 'rewards' ? 'active' : ''}`} onClick={() => setTab('rewards')}>Quà đổi ({rewards.length})</button>
        <button type="button" className={`tab-btn ${tab === 'ranks' ? 'active' : ''}`} onClick={() => setTab('ranks')}>Hạng thẻ ({ranks.length})</button>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      {tab === 'members' && (
        <>
          <div className="filter-bar">
            <div className="f-item">
              <label>Hạng thẻ</label>
              <select value={rankId} onChange={e => setRankId(e.target.value)}>
                <option value="">Tất cả</option>
                {ranks.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
              </select>
            </div>
            <div className="f-item"><label>Tên / SĐT</label><input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && loadMembers()} /></div>
            <button type="button" className="btn sm" onClick={loadMembers}>Tìm</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã</th><th>Họ tên</th><th>SĐT</th><th>Hạng</th><th className="right">Điểm KD</th><th className="right">Trọn đời</th></tr></thead>
              <tbody>
                {rows.map(m => (
                  <tr key={m.id} className="clickable" onClick={() => setOpenId(m.id)}>
                    <td className="mono">{m.code}</td><td><b>{m.name}</b></td><td>{m.phone || '—'}</td>
                    <td><span className="badge" style={{ background: m.rankColor || '#94a3b8', color: '#fff' }}>{m.rank}</span></td>
                    <td className="right"><b>{fmtNum(m.points)}</b></td><td className="right muted">{fmtNum(m.lifetimePoints)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'rewards' && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Quà đổi</th><th>Mô tả</th><th className="right">Điểm đổi</th><th className="right">Còn lại</th><th>TT</th></tr></thead>
            <tbody>
              {rewards.map(r => (
                <tr key={r.id}><td><b>{r.name}</b></td><td className="muted">{r.description || '—'}</td><td className="right">{fmtNum(r.pointCost)}</td><td className="right">{r.stock}</td>
                  <td><span className={`badge ${r.isActive ? 'success' : 'dark'}`}>{r.isActive ? 'Đang mở' : 'Ngưng'}</span></td></tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'ranks' && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Hạng</th><th className="right">Điểm tối thiểu (trọn đời)</th><th className="right">Chiết khấu</th></tr></thead>
            <tbody>
              {ranks.map(r => (
                <tr key={r.id}><td><span className="badge" style={{ background: r.colorHex, color: '#fff' }}>{r.name}</span></td>
                  <td className="right">{fmtNum(r.minLifetimePoints)}</td><td className="right">{r.discountPercent}%</td></tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {openId && <QuickMemberDetail id={openId} onClose={() => setOpenId(null)} onChanged={loadMembers} />}
      {showCreate && <QuickMemberForm onClose={() => setShowCreate(false)} onSaved={() => { setShowCreate(false); flash(true, 'Đã thêm hội viên!'); loadMembers() }} />}
    </div>
  )
}

function QuickMemberDetail({ id, onClose, onChanged }) {
  const [m, setM] = useState(null)
  const [rewards, setRewards] = useState([])
  const [amount, setAmount] = useState('')
  const [points, setPoints] = useState('')
  const [msg, setMsg] = useState(null)

  const load = () => api.quickMemberGet(id).then(setM)
  useEffect(() => { load(); api.rewards().then(r => setRewards(r.filter(x => x.isActive))) }, [id])

  const earnPurchase = async () => {
    try { const r = await api.quickMemberEarn(id, { amount: Number(amount) }); setMsg({ ok: true, text: `+${r.points} điểm` }); setAmount(''); load(); onChanged() }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  const earnManual = async () => {
    try { const r = await api.quickMemberEarn(id, { points: Number(points), note: 'Điều chỉnh SPA' }); setMsg({ ok: true, text: `${r.points >= 0 ? '+' : ''}${r.points} điểm` }); setPoints(''); load(); onChanged() }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }
  const redeem = async (rid) => {
    try { const r = await api.quickMemberRedeem(id, rid); setMsg({ ok: true, text: r.msg }); load(); onChanged() }
    catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  if (!m) return <Modal title="Đang tải..." onClose={onClose}><div className="muted">Đang tải...</div></Modal>
  return (
    <Modal title={`${m.name} (${m.code})`} size="wide" onClose={onClose}>
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="row" style={{ marginBottom: 10 }}>
        <span className="badge" style={{ background: m.rankColor || '#94a3b8', color: '#fff' }}>{m.rank}</span>
        <span className="pill">Điểm: {fmtNum(m.points)}</span>
        <span className="pill">Trọn đời: {fmtNum(m.lifetimePoints)}</span>
        <span className="muted">SĐT: {m.phone || '—'} · Tham gia: {fmtDate(m.joinedAt)}</span>
        <div className="sp" />
        <button type="button" className="btn ghost xs" onClick={() => api.exportMemberCardPdf(m.id).catch(e => setMsg({ ok: false, text: e.message }))}>In / Tải PDF Sao kê</button>
      </div>
      <div className="form-grid">
        <div><label>Tích từ giá trị mua (1đ / 1.000đ)</label><div className="picker-box"><input type="number" value={amount} onChange={e => setAmount(e.target.value)} /><button type="button" className="btn sm" onClick={earnPurchase} disabled={!amount}>Tích điểm</button></div></div>
        <div><label>Điều chỉnh thủ công</label><div className="picker-box"><input type="number" value={points} onChange={e => setPoints(e.target.value)} /><button type="button" className="btn ghost sm" onClick={earnManual} disabled={!points}>Điều chỉnh</button></div></div>
      </div>
      <div className="section-h">Đổi quà</div>
      <table style={{ marginBottom: 12 }}><tbody>{rewards.map(rw => <tr key={rw.id}><td>{rw.name}</td><td className="muted">{fmtNum(rw.pointCost)}đ · còn {rw.stock}</td><td className="right"><button type="button" className="btn xs" disabled={m.points < rw.pointCost || rw.stock <= 0} onClick={() => redeem(rw.id)}>Đổi</button></td></tr>)}</tbody></table>
      <div className="section-h">Lịch sử điểm</div>
      <table><tbody>{(m.transactions || []).map((t, i) => <tr key={i}><td>{t.type}</td><td className="muted">{t.note || t.refNo || ''}</td><td className="right">{t.points >= 0 ? '+' : ''}{fmtNum(t.points)}</td><td className="right muted">{fmtNum(t.balanceAfter)}</td><td className="muted">{fmtDateTime(t.createdAt)}</td></tr>)}</tbody></table>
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
