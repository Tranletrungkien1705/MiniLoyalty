/**
 * CrdCardsPage.jsx — Quản lý Thẻ Hội viên (Crd_Card) & Xét Hạng Thẻ (Crd_CardRank).
 * Hỗ trợ phê duyệt thẻ, đặc cách đa đại lý với WorkflowStepper và in thẻ hội viên chuẩn Gold-Amber.
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsv, fmtNum } from '../api'
import { Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'

const CARD_STEPS = ['Khởi tạo (PENDING)', 'Phê duyệt / Đặc cách', 'Hiệu lực (APPROVE)']
function cardStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'APPROVE' || s === 'FINISH') return 3
  if (s === 'PENDING') return 1
  return 0
}

export default function CrdCardsPage() {
  const [tab, setTab] = useState('cards')
  const [msg, setMsg] = useState(null)
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Thẻ Hội viên &amp; Xét Hạng Thẻ <span className="pill">port 1:1 Crd_CardController.cs &amp; Crd_CardRankController.cs</span></h1>
            <div className="muted">Quản lý vòng đời thẻ Crd_Card (45 cột) · Đặc cách đa đại lý · Xét giữ/nâng/hạ hạng thẻ</div>
          </div>
          <div className="row">
            {tab === 'cards' && <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/crd-card/export', {})}>Xuất CSV Thẻ</button>}
            {tab === 'ranks' && <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/crd-card-rank/export', {})}>Xuất CSV Xét hạng</button>}
          </div>
        </div>

        <div className="tabs">
          <button type="button" className={`tab-btn ${tab === 'cards' ? 'active' : ''}`} onClick={() => setTab('cards')}>Danh sách Thẻ (Crd_Card)</button>
          <button type="button" className={`tab-btn ${tab === 'ranks' ? 'active' : ''}`} onClick={() => setTab('ranks')}>Xét hạng thẻ (Crd_CardRank)</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'cards' ? <CardsTab flash={flash} /> : <CardRankTab flash={flash} />}
      </div>
    </div>
  )
}

function CardsTab({ flash }) {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ CardNo: '', MemberNo: '', CardTypeUse: '', CardStatus: '', Ft_PageIndex: 0, Ft_PageSize: 20 })
  const [loading, setLoading] = useState(false)
  const [showCreate, setShowCreate] = useState(false)
  const [excCard, setExcCard] = useState(null)
  const [detail, setDetail] = useState(null)

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const clean = {}
      for (const [k, v] of Object.entries(f)) if (v !== '' && v !== null) clean[k] = v
      const r = await api.crdCardsSearch(clean)
      setRows(r.items || []); setTotal(r.total || 0)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.Ft_PageIndex])

  const doAct = async (cardNo, act) => {
    try {
      if (act === 'approve') await api.crdCardApprove({ CardNo: cardNo, Remark: 'Duyệt qua SPA' })
      else if (act === 'cancel') await api.crdCardCancel({ CardNo: cardNo, Remark: 'Hủy qua SPA' })
      else if (act === 'delete') await api.crdCardDelete({ CardNo: cardNo })
      else if (act === 'apprExc') await api.crdCardApprException({ CardNo: cardNo, Remark: 'Duyệt đặc cách qua SPA' })
      flash(true, `Đã thực hiện ${act} thẻ ${cardNo}!`)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <div className="filter-bar">
        <div className="f-item"><label>Số thẻ</label><input value={filter.CardNo} onChange={e => setFilter({ ...filter, CardNo: e.target.value })} placeholder="HV000001-01" /></div>
        <div className="f-item" style={{ minWidth: 185 }}><PickerField label="Hội viên" type="member" value={filter.MemberNo} onChange={v => setFilter({ ...filter, MemberNo: v })} /></div>
        <div className="f-item">
          <label>Hạng thẻ</label>
          <select value={filter.CardTypeUse} onChange={e => setFilter({ ...filter, CardTypeUse: e.target.value })}>
            <option value="">Tất cả</option><option value="I">I</option><option value="N">N</option><option value="S">S</option><option value="G">G</option><option value="P">P</option>
          </select>
        </div>
        <div className="f-item">
          <label>Trạng thái</label>
          <select value={filter.CardStatus} onChange={e => setFilter({ ...filter, CardStatus: e.target.value })}>
            <option value="">Tất cả</option><option value="PENDING">PENDING</option><option value="APPROVE">APPROVE</option><option value="CANCEL">CANCEL</option>
          </select>
        </div>
        <button type="button" className="btn sm" onClick={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
        <div className="sp" />
        <button type="button" className="btn sm" onClick={() => setShowCreate(true)}>+ Phát hành thẻ</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Số thẻ</th><th>Hội viên</th><th>Hạng (Use/Init)</th><th className="right">Điểm KD</th>
              <th className="right">Điểm XH</th><th className="right">Lượt DV</th><th>Hiệu lực</th><th>Trạng thái</th><th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={9} rows={5} />}
            {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có thẻ.</td></tr>}
            {!loading && rows.map(c => (
              <tr key={c.cardNo} className="clickable" onClick={() => setDetail(c)}>
                <td className="mono"><b>{c.cardNo}</b> {c.flagExceptionally === '1' && <span className="pill">Đặc cách</span>}</td>
                <td>
                  <div className="mono">{c.memberNo}</div>
                  <div className="muted" style={{ fontSize: 11.5 }}>{c.memberName}</div>
                </td>
                <td><RankBadge rank={c.cardTypeUse} /> <span className="muted">({c.cardTypeInit})</span></td>
                <td className="right"><b>{fmtNum(c.pointAvail)}</b></td>
                <td className="right">{fmtNum(c.pointCardRank)}</td>
                <td className="right">{fmtNum(c.qtyVisitAvail)}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{c.effDateStart || '—'} → {c.effDateEnd || '—'}</td>
                <td><StatusBadge value={c.cardStatus} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row" style={{ gap: 4 }}>
                    {c.cardStatus === 'PENDING' && c.flagExceptionally !== '1' && (
                      <button type="button" className="btn success xs" onClick={() => doAct(c.cardNo, 'approve')}>Duyệt thẻ</button>
                    )}
                    {c.cardStatus === 'PENDING' && c.flagExceptionally === '1' && (
                      <button type="button" className="btn info xs" onClick={() => doAct(c.cardNo, 'apprExc')}>Duyệt ĐC</button>
                    )}
                    {c.cardStatus === 'APPROVE' && (
                      <>
                        <button type="button" className="btn ghost xs" onClick={() => setExcCard(c)}>Yêu cầu ĐC</button>
                        <button type="button" className="btn gray xs" onClick={() => doAct(c.cardNo, 'cancel')}>Hủy</button>
                      </>
                    )}
                    {c.cardStatus !== 'APPROVE' && (
                      <button type="button" className="btn danger xs" onClick={() => doAct(c.cardNo, 'delete')}>Xóa</button>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={filter.Ft_PageIndex + 1} pageSize={filter.Ft_PageSize} total={total} onPage={p => setFilter({ ...filter, Ft_PageIndex: p - 1 })} />

      {showCreate && (
        <CardCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={() => { setShowCreate(false); flash(true, 'Đã tạo thẻ mới!'); load(filter) }}
        />
      )}

      {excCard && (
        <RequestExceptionModal
          card={excCard}
          onClose={() => setExcCard(null)}
          onSaved={(newNo) => { setExcCard(null); flash(true, `Đã tạo phiếu đặc cách ${newNo}!`); load(filter) }}
        />
      )}

      {detail && (
        <Modal
          title={`Chi tiết Thẻ Hội viên ${detail.cardNo}`}
          size="xl"
          onClose={() => setDetail(null)}
          footer={
            <>
              <button type="button" className="btn ghost no-print" onClick={() => window.print()}>
                <Icon name="printer" size={15} /> In thẻ Hội viên
              </button>
              <button type="button" className="btn gray no-print" onClick={() => setDetail(null)}>Đóng</button>
            </>
          }
        >
          <WorkflowStepper steps={CARD_STEPS} currentIdx={cardStepIndex(detail.cardStatus)} />
          <div className="print-card-preview">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 12, flexWrap: 'wrap' }}>
              <div>
                <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: 1.2, color: '#fde68a', fontWeight: 700 }}>Hyundai Membership Card</div>
                <div style={{ fontSize: 20, fontWeight: 800, marginTop: 4 }}>{detail.memberName || detail.memberNo}</div>
                <div className="mono" style={{ fontSize: 14, color: '#fef3c7', marginTop: 2 }}>Số thẻ: {detail.cardNo} · Mã HV: {detail.memberNo}</div>
                <div style={{ fontSize: 12, color: '#fde68a', marginTop: 4 }}>Hiệu lực: {detail.effDateStart || '—'} → {detail.effDateEnd || '—'}</div>
              </div>
              <div style={{ textAlign: 'right' }}>
                <RankBadge rank={detail.cardTypeUse} />
                <div style={{ fontSize: 22, fontWeight: 800, marginTop: 6 }}>{fmtNum(detail.pointAvail)} <span style={{ fontSize: 12, fontWeight: 500 }}>điểm KD</span></div>
                <div style={{ fontSize: 11.5, color: '#fde68a' }}>Điểm XH: {fmtNum(detail.pointCardRank)} · Lượt DV: {fmtNum(detail.qtyVisitAvail)}</div>
              </div>
            </div>
          </div>
          <div className="dl">
            {Object.entries(detail).map(([k, v]) => (
              <div className="dl-item" key={k}><span className="k">{k}</span><span className="v">{Array.isArray(v) ? v.join(', ') : (v ?? '—').toString()}</span></div>
            ))}
          </div>
        </Modal>
      )}
    </>
  )
}

function CardCreateModal({ onClose, onSaved }) {
  const [f, setF] = useState({ CardNo: '', MemberNo: '', CardTypeUse: 'I', CardStatus: 'PENDING', Remark: '' })
  const [err, setErr] = useState('')
  const submit = async (e) => {
    e.preventDefault(); setErr('')
    try {
      await api.crdCardCreate(f)
      onSaved()
    } catch (ex) { setErr(ex.message) }
  }
  return (
    <Modal title="Phát hành Thẻ hội viên (Crd_Card/Create)" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="cc-form" className="btn">Lưu thẻ</button></>}>
      <form id="cc-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Số thẻ *</label><input value={f.CardNo} onChange={e => setF({ ...f, CardNo: e.target.value })} placeholder="HV000001-02" required /></div>
          <PickerField label="Hội viên" type="member" required value={f.MemberNo} onChange={v => setF({ ...f, MemberNo: v })} />
          <div>
            <label>Hạng thẻ</label>
            <select value={f.CardTypeUse} onChange={e => setF({ ...f, CardTypeUse: e.target.value })}>
              <option value="I">I</option><option value="N">N</option><option value="S">S</option><option value="G">G</option><option value="P">P</option>
            </select>
          </div>
          <div>
            <label>Trạng thái ban đầu</label>
            <select value={f.CardStatus} onChange={e => setF({ ...f, CardStatus: e.target.value })}>
              <option value="PENDING">PENDING</option><option value="APPROVE">APPROVE</option>
            </select>
          </div>
        </div>
        <div><label>Ghi chú</label><input value={f.Remark} onChange={e => setF({ ...f, Remark: e.target.value })} /></div>
      </form>
    </Modal>
  )
}

function RequestExceptionModal({ card, onClose, onSaved }) {
  const [targetRank, setTargetRank] = useState('G')
  const [dlMain, setDlMain] = useState(card.dlCodeRegis || 'DL001')
  const [dealers, setDealers] = useState([card.dlCodeRegis || 'DL001'])
  const [remark, setRemark] = useState('')
  const [showPick, setShowPick] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    if (dealers.length === 0) return setErr('Chọn ít nhất 1 đại lý sử dụng đặc cách.')
    try {
      const r = await api.crdCardRequestException({
        CardNo: card.cardNo, CardTypeUse: targetRank, DLCodeExceptionally: dlMain,
        DealerUseExceptions: dealers, Remark: remark || 'Đặc cách qua SPA'
      })
      onSaved(r.newCardNo || r.data?.crd_Card?.cardNo || '')
    } catch (ex) { setErr(ex.message) }
  }

  return (
    <Modal title={`Yêu cầu Đặc cách Thẻ ${card.cardNo}`} onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="exc-form" className="btn">Gửi yêu cầu đặc cách</button></>}>
      <form id="exc-form" onSubmit={submit}>
        <WorkflowStepper steps={['Chọn hạng đặc cách', 'Chỉ định đại lý', 'HTV phê duyệt']} currentIdx={1} />
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div>
            <label>Hạng đặc cách mới *</label>
            <select value={targetRank} onChange={e => setTargetRank(e.target.value)}>
              <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
            </select>
          </div>
          <PickerField label="Đại lý yêu cầu đặc cách" type="dealer" value={dlMain} onChange={setDlMain} />
        </div>
        <div style={{ marginBottom: 12 }}>
          <div className="row" style={{ marginBottom: 6 }}>
            <label style={{ margin: 0 }}>Danh sách Đại lý áp dụng đặc cách ({dealers.length}) *</label>
            <button type="button" className="btn ghost xs" onClick={() => setShowPick(true)}>+ Chọn đa Đại lý (Popup)</button>
          </div>
          <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>
            {dealers.map(d => (
              <span key={d} className="pill">{d} <button type="button" style={{ border: 'none', background: 'none', cursor: 'pointer', color: '#be185d', fontWeight: 700 }} onClick={() => setDealers(p => p.filter(x => x !== d))}>×</button></span>
            ))}
          </div>
        </div>
        <div><label>Lý do / Ghi chú</label><input value={remark} onChange={e => setRemark(e.target.value)} /></div>
      </form>
      {showPick && (
        <PopupPickerModal
          type="dealer"
          multi
          onClose={() => setShowPick(false)}
          onSelect={(arr) => {
            const codes = arr.map(r => getPropCI(r, 'dlcpCode')).filter(Boolean)
            setDealers(prev => Array.from(new Set([...prev, ...codes])))
          }}
        />
      )}
    </Modal>
  )
}

function CardRankTab({ flash }) {
  const [rows, setRows] = useState([])
  const [candidates, setCandidates] = useState([])
  const [loading, setLoading] = useState(false)

  const load = async () => {
    setLoading(true)
    try {
      const [hist, cand] = await Promise.all([
        api.crdCardRankSearch({}),
        api.crdCardRankForMember({})
      ])
      setRows(hist.items || [])
      setCandidates(cand.data?.lst_Crd_Card || cand.lst_Crd_Card || [])
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load() }, [])

  const actRank = async (c, type) => {
    try {
      const payload = { Lst_Crd_Card: [{ CardNo: c.cardNo, CardTypeUseExpect: c.cardTypeUseExpect, CardTypeInitExpect: c.cardTypeInitExpect }] }
      if (type === 'keep') await api.crdCardRankApproveKeep(payload)
      else if (type === 'down') await api.crdCardRankApproveDown(payload)
      else await api.crdCardRankApproveUp(payload)
      flash(true, `Đã xử lý xét hạng (${type}) cho thẻ ${c.cardNo}!`)
      load()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="section-h">
        <span>Hồ sơ thẻ đủ điều kiện Xét hạng (SearchForMember · {candidates.length})</span>
        <button type="button" className="btn ghost xs" onClick={load}>Làm mới</button>
      </div>
      <div className="table-wrap" style={{ marginBottom: 16 }}>
        <table>
          <thead><tr><th>Số thẻ</th><th>Hội viên</th><th>Hạng hiện tại</th><th>Dự kiến</th><th>ActionType</th><th className="right">Điểm XH</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <tr><td colSpan={7} className="center muted">Đang tải...</td></tr>}
            {!loading && candidates.length === 0 && <tr><td colSpan={7} className="center muted">Không có thẻ cần xét hạng.</td></tr>}
            {candidates.map(c => (
              <tr key={c.cardNo}>
                <td className="mono"><b>{c.cardNo}</b></td>
                <td>{c.memberNo} · {c.memberName}</td>
                <td><RankBadge rank={c.cardTypeUse} /></td>
                <td><RankBadge rank={c.cardTypeUseExpect} /></td>
                <td><span className="pill">{c.rankActionType}</span></td>
                <td className="right">{fmtNum(c.pointCardRank)}</td>
                <td>
                  <div className="row" style={{ gap: 4 }}>
                    <button type="button" className="btn success xs" onClick={() => actRank(c, 'up')}>Nâng hạng</button>
                    <button type="button" className="btn info xs" onClick={() => actRank(c, 'keep')}>Giữ hạng</button>
                    <button type="button" className="btn warning xs" onClick={() => actRank(c, 'down')}>Hạ hạng</button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="section-h"><span>Lịch sử Xét hạng (Crd_CardRank · {rows.length})</span></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã XH</th><th>Số thẻ</th><th>Hội viên</th><th>Loại</th><th>Hạng cũ → Mới</th><th>Điểm XH</th><th>Ngày tạo</th></tr></thead>
          <tbody>
            {rows.map((r, i) => (
              <tr key={(r.cardRankNo || i) + '_' + i}>
                <td className="mono">{r.cardRankNo}</td>
                <td className="mono">{r.cardNo}</td>
                <td className="mono">{r.memberNo}</td>
                <td><span className="pill">{r.rankActionType}</span></td>
                <td>{r.cardTypeUseBefore} → <b>{r.cardTypeUseAfter}</b></td>
                <td className="right">{fmtNum(r.pointCardRank)}</td>
                <td className="muted">{r.createDTimeUTC}</td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có lịch sử xét hạng.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  )
}
