/**
 * CrdCardsPage.jsx — Quản lý Thẻ Hội viên & Xét Hạng Thẻ.
 * Hỗ trợ thanh lọc thu gọn, ngăn kéo chi tiết thẻ, đặc cách đa đại lý và quy trình xét nâng/giữ/hạ hạng hội viên.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, fmtDate, fmtDateTime, fmtNum, monthIso } from '../api'
import { CollapsibleFilterBar, DetailDrawer, Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import MemberDetailDrawer from '../components/MemberDetailDrawer'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'
import { VinaSavedViewsBar } from '../vinacore-ui/index.js'

const CARD_STEPS = ['Khởi tạo', 'Phê duyệt / Đặc cách', 'Hiệu lực']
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
            <h1 className="card-title">Thẻ Hội viên &amp; Xét Hạng Thẻ</h1>
            <div className="muted">Quản lý vòng đời kỳ thẻ thành viên, duyệt đặc cách đa đại lý và xét nâng / giữ / hạ hạng định kỳ</div>
          </div>
        </div>

        <div className="tabs">
          <button type="button" className={`tab-btn ${tab === 'cards' ? 'active' : ''}`} onClick={() => setTab('cards')}>Danh sách Thẻ hội viên</button>
          <button type="button" className={`tab-btn ${tab === 'ranks' ? 'active' : ''}`} onClick={() => setTab('ranks')}>Xét hạng hội viên</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'cards' ? <CardsTab flash={flash} /> : <CardRankTab flash={flash} />}
      </div>
    </div>
  )
}

function CardsTab({ flash }) {
  const rank = useSearchParams()[0].get('rank') || ''
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ CardNo: '', MemberNo: '', CardTypeUse: rank, CardStatus: rank && 'APPROVE', Ft_PageIndex: 0, Ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [showCreate, setShowCreate] = useState(false)
  const [excCard, setExcCard] = useState(null)
  const [detail, setDetail] = useState(null)
  const [memberDrawer, setMemberDrawer] = useState(null)

  const activeCount = useMemo(
    () => Object.entries(filter).filter(([k, v]) => !k.startsWith('Ft_') && v !== '' && v !== null).length,
    [filter]
  )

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
  useEffect(() => { load(filter) }, [filter.Ft_PageIndex, filter.Ft_PageSize])

  useVinaPageExport({
    label: 'Danh sách Thẻ Hội viên',
    onExcel: () => api.exportTableXlsx({
      title: 'DANH SÁCH THẺ HỘI VIÊN LOYALTY',
      sheetName: 'TheHoiVien',
      fileName: 'danh-sach-the-hoi-vien.xlsx',
      columns: [
        { header: 'Mã kỳ thẻ', key: 'cardNo', width: 18 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Tên hội viên', key: 'memberName', width: 24 },
        { header: 'Hạng SD', key: 'cardTypeUse', width: 10 },
        { header: 'Hạng thực', key: 'cardTypeInit', width: 10 },
        { header: 'Điểm khả dụng', key: 'pointAvail', width: 14, align: 'right' },
        { header: 'Điểm xét hạng', key: 'pointCardRank', width: 14, align: 'right' },
        { header: 'Lượt DV', key: 'qtyVisitAvail', width: 10, align: 'right' },
        { header: 'Trạng thái', key: 'cardStatus', width: 14 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'DANH SÁCH THẺ HỘI VIÊN LOYALTY',
      subtitle: `${rows.length} kỳ thẻ hiển thị (Tổng ${total})`,
      fileName: 'danh-sach-the-hoi-vien.pdf',
      columns: [
        { header: 'Mã kỳ thẻ', key: 'cardNo', width: 16 },
        { header: 'Tên hội viên', key: 'memberName', width: 22 },
        { header: 'Hạng', key: 'cardTypeUse', width: 8 },
        { header: 'Điểm KD', key: 'pointAvail', width: 12, align: 'right' },
        { header: 'Điểm XH', key: 'pointCardRank', width: 12, align: 'right' },
        { header: 'Trạng thái', key: 'cardStatus', width: 13 }
      ],
      rows
    })
  }, [rows, total])

  const openMemberByNo = async (memberNo) => {
    try {
      const r = await api.crdMembersSearch({ MemberNo: memberNo, Ft_PageIndex: 0, Ft_PageSize: 1 })
      const hit = r.items?.[0]
      if (hit) setMemberDrawer(hit)
      else flash(false, `Không tìm thấy hồ sơ hội viên ${memberNo}.`)
    } catch (e) { flash(false, e.message) }
  }

  const doAct = async (cardNo, act) => {
    try {
      if (act === 'approve') await api.crdCardApprove({ CardNo: cardNo, Remark: 'Duyệt thẻ' })
      else if (act === 'cancel') await api.crdCardCancel({ CardNo: cardNo, Remark: 'Hủy thẻ' })
      else if (act === 'delete') await api.crdCardDelete({ CardNo: cardNo })
      else if (act === 'apprExc') await api.crdCardApprException({ CardNo: cardNo, Remark: 'Duyệt đặc cách' })
      flash(true, `Đã xử lý thẻ ${cardNo} thành công!`)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <VinaSavedViewsBar
        appCode="miniloyalty"
        screenKey="crd-cards"
        apiBaseUrl="/api/v1/saved-views"
        currentFilters={{
          CardNo: filter.CardNo,
          MemberNo: filter.MemberNo,
          CardTypeUse: filter.CardTypeUse,
          CardStatus: filter.CardStatus,
        }}
        defaultViews={[
          { id: 'cards-platinum', name: 'Thẻ Bạch kim (P)', isPinned: true, filters: { CardTypeUse: 'P', CardStatus: 'APPROVE' } },
          { id: 'cards-gold', name: 'Thẻ Vàng (G)', isPinned: true, filters: { CardTypeUse: 'G', CardStatus: 'APPROVE' } },
          { id: 'cards-pending', name: 'Thẻ chờ duyệt', isPinned: false, filters: { CardStatus: 'PENDING' } },
        ]}
        onApplyView={(f) => {
          const nf = {
            CardNo: f.CardNo || '',
            MemberNo: f.MemberNo || '',
            CardTypeUse: f.CardTypeUse || '',
            CardStatus: f.CardStatus || '',
            Ft_PageIndex: 0,
            Ft_PageSize: filter.Ft_PageSize,
          }
          setFilter(nf)
          load(nf)
        }}
        onResetFilters={() => {
          const nf = { CardNo: '', MemberNo: '', CardTypeUse: '', CardStatus: '', Ft_PageIndex: 0, Ft_PageSize: filter.Ft_PageSize }
          setFilter(nf)
          load(nf)
        }}
      />

      <CollapsibleFilterBar
        title="Bộ lọc danh sách thẻ"
        activeCount={activeCount}
        onSearch={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); load(nf) }}
        onReset={() => { const nf = { CardNo: '', MemberNo: '', CardTypeUse: '', CardStatus: '', Ft_PageIndex: 0, Ft_PageSize: 15 }; setFilter(nf); load(nf) }}
        headerActions={
          <button type="button" className="btn xs" onClick={() => setShowCreate(true)}>+ Phát hành thẻ</button>
        }
      >
        <div><label>Mã kỳ thẻ</label><input value={filter.CardNo} onChange={e => setFilter({ ...filter, CardNo: e.target.value })} placeholder="HV000001-01" /></div>
        <PickerField label="Mã hội viên" type="member" value={filter.MemberNo} onChange={v => setFilter({ ...filter, MemberNo: v })} />
        <div>
          <label>Hạng sử dụng</label>
          <select value={filter.CardTypeUse} onChange={e => setFilter({ ...filter, CardTypeUse: e.target.value })}>
            <option value="">Tất cả hạng</option>
            <option value="I">I — Tiêu chuẩn</option><option value="N">N — Xe mới</option>
            <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
          </select>
        </div>
        <div>
          <label>Trạng thái thẻ</label>
          <select value={filter.CardStatus} onChange={e => setFilter({ ...filter, CardStatus: e.target.value })}>
            <option value="">Tất cả</option><option value="PENDING">Chờ duyệt</option><option value="APPROVE">Đã duyệt</option><option value="CANCEL">Đã hủy</option>
          </select>
        </div>
      </CollapsibleFilterBar>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Mã kỳ thẻ</th><th>Hội viên</th><th>Hạng (SD / Thực)</th><th className="right">Điểm khả dụng</th>
              <th className="right">Điểm xét hạng</th><th className="right">Lượt DV</th><th>Hiệu lực kỳ thẻ</th><th>Trạng thái</th><th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={9} rows={5} />}
            {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có thẻ phù hợp.</td></tr>}
            {!loading && rows.map(c => (
              <tr key={c.cardNo} className="clickable" onClick={() => setDetail(c)}>
                <td>
                  <button type="button" className="code-link" onClick={e => { e.stopPropagation(); setDetail(c) }}>{c.cardNo}</button>
                  {c.flagExceptionally === '1' && <span className="pill" style={{ marginLeft: 6 }}>Đặc cách</span>}
                </td>
                <td onClick={e => e.stopPropagation()}>
                  <button type="button" className="code-link" onClick={() => openMemberByNo(c.memberNo)}>{c.memberNo}</button>
                  <div className="muted" style={{ fontSize: 11.5 }}>{c.memberName}</div>
                </td>
                <td><RankBadge rank={c.cardTypeUse} /> <span className="muted">(Thực: {c.cardTypeInit})</span></td>
                <td className="right tnum"><b>{fmtNum(c.pointAvail)}</b></td>
                <td className="right tnum">{fmtNum(c.pointCardRank)}</td>
                <td className="right tnum">{fmtNum(c.qtyVisitAvail)}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{fmtDate(c.effDateStart)} → {fmtDate(c.effDateEnd)}</td>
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
                        <button type="button" className="btn ghost xs" onClick={() => setExcCard(c)}>YC đặc cách</button>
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
      <Pager
        page={filter.Ft_PageIndex + 1}
        pageSize={filter.Ft_PageSize}
        total={total}
        onPage={p => setFilter({ ...filter, Ft_PageIndex: p - 1 })}
        onPageSize={ps => setFilter({ ...filter, Ft_PageSize: ps, Ft_PageIndex: 0 })}
      />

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
        <DetailDrawer
          title={`Chi tiết Thẻ Hội viên — ${detail.cardNo}`}
          subtitle={detail.memberName || detail.memberNo}
          narrow
          onClose={() => setDetail(null)}
          headerExtra={
            <button type="button" className="btn ghost sm" onClick={() => window.print()}>
              <Icon name="printer" size={14} /> In thẻ
            </button>
          }
        >
          <WorkflowStepper steps={CARD_STEPS} currentIdx={cardStepIndex(detail.cardStatus)} />
          <div className="print-card-preview">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 12, flexWrap: 'wrap' }}>
              <div>
                <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: 1.2, color: '#fde68a', fontWeight: 700 }}>VinaCore Membership Card</div>
                <div style={{ fontSize: 20, fontWeight: 800, marginTop: 4 }}>{detail.memberName || detail.memberNo}</div>
                <div className="mono" style={{ fontSize: 13.5, color: '#fef3c7', marginTop: 2 }}>Số thẻ: {detail.cardNo} · Mã HV: {detail.memberNo}</div>
                <div style={{ fontSize: 12, color: '#d1fae5', marginTop: 4 }}>Hiệu lực: {fmtDate(detail.effDateStart)} → {fmtDate(detail.effDateEnd)}</div>
              </div>
              <div style={{ textAlign: 'right' }}>
                <RankBadge rank={detail.cardTypeUse} />
                <div style={{ fontSize: 22, fontWeight: 800, marginTop: 6 }}>{fmtNum(detail.pointAvail)} <span style={{ fontSize: 12, fontWeight: 500 }}>điểm KD</span></div>
                <div style={{ fontSize: 11.5, color: '#d1fae5' }}>Điểm XH: {fmtNum(detail.pointCardRank)} · Lượt DV: {fmtNum(detail.qtyVisitAvail)}</div>
              </div>
            </div>
          </div>
          <div className="dl">
            <div className="dl-item"><span className="k">Mã kỳ thẻ</span><span className="v mono">{detail.cardNo}</span></div>
            <div className="dl-item"><span className="k">Mã hội viên</span><span className="v mono">{detail.memberNo}</span></div>
            <div className="dl-item"><span className="k">Hạng sử dụng</span><span className="v"><RankBadge rank={detail.cardTypeUse} /></span></div>
            <div className="dl-item"><span className="k">Hạng thực</span><span className="v"><RankBadge rank={detail.cardTypeInit} /></span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={detail.cardStatus} /></span></div>
            <div className="dl-item"><span className="k">Đại lý đăng ký</span><span className="v">{detail.dlCodeRegis || '—'}</span></div>
            <div className="dl-item"><span className="k">Điểm khả dụng</span><span className="v tnum">{fmtNum(detail.pointAvail)}</span></div>
            <div className="dl-item"><span className="k">Điểm xét hạng</span><span className="v tnum">{fmtNum(detail.pointCardRank)}</span></div>
            <div className="dl-item"><span className="k">Lượt DV khả dụng</span><span className="v tnum">{fmtNum(detail.qtyVisitAvail)}</span></div>
            <div className="dl-item"><span className="k">Ngày tạo</span><span className="v mono">{fmtDateTime(detail.createDTimeUTC)}</span></div>
            <div className="dl-item"><span className="k">Ngày duyệt</span><span className="v mono">{fmtDateTime(detail.approveDTimeUTC)}</span></div>
            <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{detail.remark || '—'}</span></div>
          </div>
        </DetailDrawer>
      )}

      {memberDrawer && (
        <MemberDetailDrawer
          member={memberDrawer}
          onClose={() => setMemberDrawer(null)}
          onChanged={() => load(filter)}
        />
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
    <Modal title="Phát hành Thẻ hội viên mới" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="cc-form" className="btn">Lưu thẻ</button></>}>
      <form id="cc-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Số thẻ *</label><input value={f.CardNo} onChange={e => setF({ ...f, CardNo: e.target.value })} placeholder="HV000001-02" required /></div>
          <PickerField label="Hội viên" type="member" required value={f.MemberNo} onChange={v => setF({ ...f, MemberNo: v })} />
          <div>
            <label>Hạng thẻ</label>
            <select value={f.CardTypeUse} onChange={e => setF({ ...f, CardTypeUse: e.target.value })}>
              <option value="I">I — Tiêu chuẩn</option><option value="N">N — Xe mới</option><option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
            </select>
          </div>
          <div>
            <label>Trạng thái ban đầu</label>
            <select value={f.CardStatus} onChange={e => setF({ ...f, CardStatus: e.target.value })}>
              <option value="PENDING">Chờ duyệt</option><option value="APPROVE">Duyệt ngay</option>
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
        DealerUseExceptions: dealers, Remark: remark || 'Đề xuất đặc cách'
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
            <button type="button" className="btn ghost xs" onClick={() => setShowPick(true)}>+ Chọn đa Đại lý</button>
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
  const [tierSyncRows, setTierSyncRows] = useState([])
  const [policies, setPolicies] = useState([])
  const [loading, setLoading] = useState(false)
  const [rankFilter, setRankFilter] = useState({
    EvalMonth: monthIso(),
    MemberNo: '',
    CardNo: '',
    CarNo: '',
    CardTypeUse: '',
    RankActionType: ''
  })

  const evalMonthToEndDate = (ym) => {
    if (!ym || !/^\d{4}-\d{2}$/.test(ym)) return undefined
    const [y, m] = ym.split('-').map(Number)
    const lastDay = new Date(y, m, 0).getDate()
    return `${y}-${String(m).padStart(2, '0')}-${String(lastDay).padStart(2, '0')}`
  }

  const load = async (f = rankFilter) => {
    setLoading(true)
    try {
      const [hist, cand, evalRes, polRes] = await Promise.all([
        api.crdCardRankSearch({
          EvalMonth: f.EvalMonth || undefined,
          EffDateEnd: evalMonthToEndDate(f.EvalMonth),
          MemberNo: f.MemberNo || undefined,
          CardNo: f.CardNo || undefined,
          CarNo: f.CarNo || undefined,
          CardTypeUse: f.CardTypeUse || undefined,
          RankActionType: f.RankActionType || undefined
        }),
        api.crdCardRankForMember({
          MemberNo: f.MemberNo || undefined,
          CardNo: f.CardNo || undefined
        }),
        api.tierEval({ memberNo: f.MemberNo || undefined }),
        api.rankPolicies()
      ])
      setRows(hist.items || [])
      const rawCand = cand.data?.lst_Crd_CardRank || cand.data?.lst_Crd_Card || cand.lst_Crd_Card || []
      setCandidates(rawCand)
      setTierSyncRows(evalRes?.items || [])
      setPolicies(polRes?.items || [])
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(rankFilter) }, [])

  useVinaPageExport({
    label: 'Xét hạng Hội viên & Lịch sử Hạng',
    onExcel: () => api.exportTableXlsx({
      title: 'XÉT HẠNG HỘI VIÊN ĐỊNH KỲ (I/N/S/G/P)',
      sheetName: 'XetHang',
      fileName: 'xet-hang-hoi-vien.xlsx',
      columns: [
        { header: 'Mã kỳ thẻ', key: 'cardNo', width: 18 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Hội viên', key: 'memberName', width: 24 },
        { header: 'Hạng hiện tại', key: 'cardTypeUse', width: 12 },
        { header: 'Hạng đề xuất', key: 'cardTypeUseExpect', width: 12 },
        { header: 'Điểm xét hạng', key: 'pointCardRank', width: 14, align: 'right' }
      ],
      rows: candidates.length ? candidates : rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'XÉT HẠNG HỘI VIÊN ĐỊNH KỲ (I/N/S/G/P)',
      subtitle: `${candidates.length} đề xuất · ${rows.length} lịch sử xét hạng`,
      fileName: 'xet-hang-hoi-vien.pdf',
      columns: [
        { header: 'Mã thẻ', key: 'cardNo', width: 16 },
        { header: 'Hội viên', key: 'memberName', width: 22 },
        { header: 'Hiện tại', key: 'cardTypeUse', width: 12 },
        { header: 'Đề xuất', key: 'cardTypeUseExpect', width: 12 },
        { header: 'Điểm XH', key: 'pointCardRank', width: 14, align: 'right' }
      ],
      rows: candidates.length ? candidates : rows
    })
  }, [candidates, rows])

  const runTierSync = async (applyUpgrades) => {
    try {
      const res = await api.tierSync({ applyUpgrades, memberNo: rankFilter.MemberNo || undefined })
      flash(true, `Đã đồng bộ ${res.syncedCards} thẻ ↔ hội viên · Nâng hạng ${res.upgradedCount} thẻ theo Mst_RankPolicy!`)
      load(rankFilter)
    } catch (e) { flash(false, e.message) }
  }

  const actRank = async (c, type) => {
    try {
      if (type === 'up') {
        await api.crdCardRankApproveUp({ CardNo: c.cardNo })
      } else {
        const payload = { Lst_Crd_Card: [{ CardNo: c.cardNo, CardTypeUseExpect: c.cardTypeUseExpect, CardTypeInitExpect: c.cardTypeInitExpect }] }
        if (type === 'keep') await api.crdCardRankApproveKeep(payload)
        else await api.crdCardRankApproveDown(payload)
      }
      flash(true, `Đã xử lý xét hạng cho thẻ ${c.cardNo}!`)
      load(rankFilter)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <CollapsibleFilterBar
        title="Điều kiện xét hạng hội viên"
        onSearch={() => load(rankFilter)}
        onReset={() => {
          const nf = { EvalMonth: monthIso(), MemberNo: '', CardNo: '', CarNo: '', CardTypeUse: '', RankActionType: '' }
          setRankFilter(nf); load(nf)
        }}
      >
        <div><label>Tháng xét hạng *</label><input type="month" value={rankFilter.EvalMonth} onChange={e => setRankFilter({ ...rankFilter, EvalMonth: e.target.value })} /></div>
        <div><label>Mã hội viên</label><input value={rankFilter.MemberNo} onChange={e => setRankFilter({ ...rankFilter, MemberNo: e.target.value })} placeholder="HV000001" /></div>
        <div><label>Mã kỳ xét hạng</label><input value={rankFilter.CardNo} onChange={e => setRankFilter({ ...rankFilter, CardNo: e.target.value })} placeholder="HV000001-01" /></div>
        <div><label>Biển số xe</label><input value={rankFilter.CarNo} onChange={e => setRankFilter({ ...rankFilter, CarNo: e.target.value })} placeholder="30A-..." /></div>
        <div>
          <label>Hạng sử dụng</label>
          <select value={rankFilter.CardTypeUse} onChange={e => setRankFilter({ ...rankFilter, CardTypeUse: e.target.value })}>
            <option value="">Tất cả</option>
            <option value="I">I — Tiêu chuẩn</option><option value="N">N — Xe mới</option>
            <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
          </select>
        </div>
        <div>
          <label>Loại xét hạng</label>
          <select value={rankFilter.RankActionType} onChange={e => setRankFilter({ ...rankFilter, RankActionType: e.target.value })}>
            <option value="">Tất cả</option>
            <option value="UP">Tăng hạng</option>
            <option value="KEEP">Duy trì</option>
            <option value="DOWN">Giảm hạng</option>
          </select>
        </div>
      </CollapsibleFilterBar>

      <div className="section-h">
        <span>Hồ sơ thẻ đủ điều kiện Xét hạng ({rows.length})</span>
        <button type="button" className="btn ghost xs" onClick={() => load(rankFilter)}>Làm mới</button>
      </div>
      <div className="table-wrap" style={{ marginBottom: 16 }}>
        <table>
          <thead><tr><th>Mã kỳ xét hạng</th><th>Hội viên</th><th>Hạng hiện tại</th><th>Hạng đề xuất</th><th>Loại xét hạng</th><th className="right">Điểm XH kỳ</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <SkeletonRows cols={7} rows={3} />}
            {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 16 }}>Không có thẻ cần xét hạng trong bộ lọc.</td></tr>}
            {!loading && rows.map(c => (
              <tr key={c.cardNo}>
                <td className="mono"><b>{c.cardNo}</b></td>
                <td>{c.memberNo} · {c.memberName}</td>
                <td><RankBadge rank={c.cardTypeUse} /></td>
                <td><RankBadge rank={c.cardTypeUseExpect} /></td>
                <td><span className="pill">{c.rankActionType}</span></td>
                <td className="right tnum">{fmtNum(c.pointCardRank)}</td>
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

      <div className="section-h">
        <span>Quy tắc Ngưỡng Nâng hạng &amp; Đồng bộ Crd_Card ↔ Crd_Member ({tierSyncRows.length} thẻ)</span>
        <div className="row" style={{ gap: 6 }}>
          <button type="button" className="btn ghost xs" onClick={() => runTierSync(false)}>Đồng bộ Thẻ ↔ Hội viên</button>
          <button type="button" id="btn-tier-sync-apply" className="btn xs" onClick={() => runTierSync(true)}>Đồng bộ &amp; Nâng hạng đủ ĐK</button>
        </div>
      </div>
      {policies.length > 0 && (
        <div className="row" style={{ marginBottom: 10, gap: 6, flexWrap: 'wrap' }}>
          {policies.map(p => (
            <span key={p.cardType} className="pill">
              <b>{p.cardType}</b>: Lên hạng ≥ {fmtNum(p.pointUpBegin)}đ ({p.qtyVisitUpBegin} lượt) · Giữ ≥ {fmtNum(p.pointKeepBegin)}đ
            </span>
          ))}
        </div>
      )}
      <div className="table-wrap" style={{ marginBottom: 16 }}>
        <table>
          <thead><tr><th>Mã thẻ</th><th>Hội viên</th><th>Hạng hiện tại</th><th>Hạng đủ ĐK</th><th className="right">Điểm XH Thẻ / HV</th><th className="right">Lượt DV</th><th>Đồng bộ</th></tr></thead>
          <tbody>
            {tierSyncRows.slice(0, 15).map(t => (
              <tr key={t.cardNo}>
                <td className="mono"><b>{t.cardNo}</b></td>
                <td>{t.memberNo} · {t.memberName}</td>
                <td><RankBadge rank={t.currentUseTier} /></td>
                <td><RankBadge rank={t.eligibleTier} /></td>
                <td className="right tnum">{fmtNum(t.cardPointRank)} / {fmtNum(t.memberPointRank)}</td>
                <td className="right tnum">{fmtNum(t.cardVisits)}</td>
                <td>{t.isOutOfSync ? <span className="badge warning">Cần đồng bộ</span> : <span className="badge success">Khớp 1:1</span>}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="section-h"><span>Lịch sử Xét hạng đã xử lý ({candidates.length})</span></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã phiếu xét hạng</th><th>Mã kỳ thẻ</th><th>Hội viên</th><th>Loại</th><th>Hạng cũ → Mới</th><th className="right">Điểm XH</th><th>Ngày thực hiện</th></tr></thead>
          <tbody>
            {candidates.map((r, i) => (
              <tr key={(r.cardRankNo || i) + '_' + i}>
                <td className="mono">{r.cardRankNo}</td>
                <td className="mono">{r.cardNo}</td>
                <td className="mono">{r.memberNo}</td>
                <td><span className="pill">{r.rankActionType}</span></td>
                <td>{r.cardTypeUseBefore} → <b>{r.cardTypeUseAfter}</b></td>
                <td className="right tnum">{fmtNum(r.pointCardRank)}</td>
                <td className="muted mono">{fmtDateTime(r.createDTimeUTC)}</td>
              </tr>
            ))}
            {candidates.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 16 }}>Chưa có lịch sử xét hạng.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  )
}
