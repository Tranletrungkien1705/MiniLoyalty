/**
 * PromotionsVouchersPage.jsx — Quản lý Chương trình Ưu đãi, Voucher Xe mới,
 * CT Tặng điểm Xe mới, Voucher Hội viên và Ghi nhận Sử dụng Ưu đãi.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, fmtDate, fmtDateTime, fmtNum, todayIso } from '../api'
import { CollapsibleFilterBar, DetailDrawer, Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

const PRM_STEPS = ['Khởi tạo', 'Phê duyệt (A)', 'Hiệu lực (F)']
function prmStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH') return 3
  if (s === 'APPROVE') return 2
  if (s === 'PENDING') return 1
  return 0
}

export default function PromotionsVouchersPage({ initialTab = 'promo' }) {
  const [sp] = useSearchParams()
  const urlTab = sp.get('tab')
  const resolvedInit = urlTab && ['promo', 'voucherNew', 'carNew', 'memberVc', 'usePromo'].includes(urlTab) ? urlTab : initialTab
  const [tab, setTab] = useState(resolvedInit)
  const [msg, setMsg] = useState(null)
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  useEffect(() => {
    const t = sp.get('tab')
    if (t && ['promo', 'voucherNew', 'carNew', 'memberVc', 'usePromo'].includes(t)) {
      setTab(t)
    } else {
      setTab(initialTab)
    }
  }, [initialTab, sp])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Chương trình Ưu đãi &amp; Voucher</h1>
            <div className="muted">Thiết lập chương trình ưu đãi theo hạng thẻ, tặng Voucher / điểm mua xe mới và ghi nhận sử dụng ưu đãi tại xưởng 3S</div>
          </div>
        </div>

        <div className="tabs">
          <button type="button" id="tab-promo" className={`tab-btn ${tab === 'promo' ? 'active' : ''}`} onClick={() => setTab('promo')}>Quản lý CT Ưu đãi</button>
          <button type="button" id="tab-vnew" className={`tab-btn ${tab === 'voucherNew' ? 'active' : ''}`} onClick={() => setTab('voucherNew')}>CT tặng Voucher xe mới</button>
          <button type="button" id="tab-carnew" className={`tab-btn ${tab === 'carNew' ? 'active' : ''}`} onClick={() => setTab('carNew')}>CT tặng điểm xe mới</button>
          <button type="button" id="tab-mvc" className={`tab-btn ${tab === 'memberVc' ? 'active' : ''}`} onClick={() => setTab('memberVc')}>Voucher Hội viên</button>
          <button type="button" id="tab-usep" className={`tab-btn ${tab === 'usePromo' ? 'active' : ''}`} onClick={() => setTab('usePromo')}>Ghi nhận sử dụng ưu đãi</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'promo' && <PromoProgramsTab flash={flash} />}
        {tab === 'voucherNew' && <VoucherNewCarTab flash={flash} />}
        {tab === 'carNew' && <CarNewPointsTab flash={flash} />}
        {tab === 'memberVc' && <MemberVoucherTab flash={flash} />}
        {tab === 'usePromo' && <DealUsePromotionTab flash={flash} />}
      </div>
    </div>
  )
}

/* ============================================================================
   TAB 1: Chương trình Ưu đãi
   ============================================================================ */
function PromoProgramsTab({ flash }) {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [dtls, setDtls] = useState([])
  const [specs, setSpecs] = useState([])
  const [kw, setKw] = useState('')
  const [flagActive, setFlagActive] = useState('')
  const [loading, setLoading] = useState(false)
  const [showCreate, setShowCreate] = useState(false)
  const [selected, setSelected] = useState(null)

  const load = async (q = kw, active = flagActive) => {
    setLoading(true)
    try {
      const r = await api.promoGet({ KeyWord: q, FlagActive: active })
      setRows(r.lst_Mst_PromotionProgram || [])
      setDtls(r.lst_Mst_PromotionProgramDtl || [])
      setSpecs(r.lst_Mst_PromotionProgramSpec || [])
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load('', '') }, [])

  useVinaPageExport({
    label: 'Chương trình Ưu đãi theo Hạng thẻ',
    onExcel: () => api.exportTableXlsx({
      title: 'DANH SÁCH CHƯƠNG TRÌNH ƯU ĐÃI THEO HẠNG THẺ',
      sheetName: 'Promotions',
      fileName: 'chuong-trinh-uu-dai.xlsx',
      columns: [
        { header: 'Mã CT', key: 'prProgramCode', width: 16 },
        { header: 'Tên chương trình', key: 'prProgramName', width: 32 },
        { header: 'Từ ngày', key: 'effDateStart', width: 14 },
        { header: 'Đến ngày', key: 'effDateEnd', width: 14 },
        { header: 'Trạng thái', key: 'flagActive', width: 12 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'DANH SÁCH CHƯƠNG TRÌNH ƯU ĐÃI THEO HẠNG THẺ',
      subtitle: `${rows.length} chương trình ưu đãi`,
      fileName: 'chuong-trinh-uu-dai.pdf',
      columns: [
        { header: 'Mã CT', key: 'prProgramCode', width: 16 },
        { header: 'Tên chương trình', key: 'prProgramName', width: 34 },
        { header: 'Từ ngày', key: 'effDateStart', width: 14 },
        { header: 'Đến ngày', key: 'effDateEnd', width: 14 },
        { header: 'TT', key: 'flagActive', width: 10 }
      ],
      rows
    })
  }, [rows])

  const del = async (code) => {
    try {
      await api.promoDelete({ PrProgramCode: code })
      flash(true, `Đã xóa chương trình ${code}!`)
      setSelected(null)
      load(kw, flagActive)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <CollapsibleFilterBar
        title="Bộ lọc chương trình ưu đãi"
        activeCount={(kw ? 1 : 0) + (flagActive ? 1 : 0)}
        onSearch={() => load(kw, flagActive)}
        onReset={() => { setKw(''); setFlagActive(''); load('', '') }}
        headerActions={
          <button type="button" id="btn-new-promo" className="btn xs" onClick={() => setShowCreate(true)}>+ Tạo Chương trình Ưu đãi</button>
        }
      >
        <div><label>Mã / Tên chương trình</label><input value={kw} onChange={e => setKw(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(kw, flagActive)} placeholder="PRM-..." /></div>
        <div>
          <label>Trạng thái hiệu lực</label>
          <select value={flagActive} onChange={e => setFlagActive(e.target.value)}>
            <option value="">Tất cả</option>
            <option value="1">Đang hoạt động</option>
            <option value="0">Ngưng áp dụng</option>
          </select>
        </div>
      </CollapsibleFilterBar>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead><tr><th>Mã CT</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Phạm vi ĐL</th><th>Định mức theo hạng</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <SkeletonRows cols={7} rows={4} />}
            {!loading && rows.map(p => {
              const pDtls = dtls.filter(d => d.prProgramCode === p.prProgramCode)
              const pSpecs = specs.filter(s => s.prProgramCode === p.prProgramCode)
              return (
                <tr key={p.prProgramCode} className="clickable" data-no-row-detail="true" onClick={() => nav(`/promotions/${encodeURIComponent(p.prProgramCode)}`)}>
                  <td><button type="button" className="code-link" onClick={e => { e.stopPropagation(); nav(`/promotions/${encodeURIComponent(p.prProgramCode)}`) }}>{p.prProgramCode}</button></td>
                  <td><b>{p.prProgramName}</b><div className="muted" style={{ fontSize: 11.5 }}>{p.remark || ''}</div></td>
                  <td className="mono" style={{ fontSize: 12 }}>{fmtDate(p.effDateStart)} → {fmtDate(p.effDateEnd)}</td>
                  <td>{p.flagAllDL === '1' ? <span className="pill">Tất cả ĐL</span> : `${pSpecs.length} ĐL`}</td>
                  <td style={{ fontSize: 12 }}>{pDtls.map(d => `${d.cardType}: ${d.qty} ${d.unit}`).join(' · ') || '—'}</td>
                  <td><StatusBadge value={p.flagActive} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row" style={{ gap: 4 }}>
                      <button type="button" className="btn ghost xs" onClick={() => nav(`/promotions/${encodeURIComponent(p.prProgramCode)}`)}>Chi tiết ›</button>
                      <button type="button" className="btn danger xs" onClick={() => del(p.prProgramCode)}>Xóa</button>
                    </div>
                  </td>
                </tr>
              )
            })}
            {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Chưa có chương trình ưu đãi.</td></tr>}
          </tbody>
        </table>
      </div>

      {showCreate && (
        <PromoCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(code) => { setShowCreate(false); flash(true, `Đã lưu chương trình ${code}!`); load(kw, flagActive) }}
        />
      )}

      {selected && (
        <DetailDrawer
          title={`Chi tiết Chương trình Ưu đãi — ${selected.p.prProgramCode}`}
          subtitle={selected.p.prProgramName}
          narrow
          onClose={() => setSelected(null)}
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Mã CT</span><span className="v mono">{selected.p.prProgramCode}</span></div>
            <div className="dl-item"><span className="k">Tên chương trình</span><span className="v">{selected.p.prProgramName}</span></div>
            <div className="dl-item"><span className="k">Hiệu lực</span><span className="v mono">{fmtDate(selected.p.effDateStart)} → {fmtDate(selected.p.effDateEnd)}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={selected.p.flagActive} /></span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{selected.p.remark || '—'}</span></div>
          </div>
          <div className="section-h">Định mức theo Hạng thẻ ({selected.pDtls.length})</div>
          <div className="table-wrap" style={{ marginBottom: 14 }}>
            <table>
              <thead><tr><th>Hạng thẻ</th><th className="right">Số lượng</th><th>ĐVT</th><th>Trạng thái</th></tr></thead>
              <tbody>{selected.pDtls.map((d, i) => <tr key={i}><td><RankBadge rank={d.cardType} /></td><td className="right tnum">{d.qty}</td><td>{d.unit}</td><td><StatusBadge value={d.flagActive} /></td></tr>)}</tbody>
            </table>
          </div>
          {selected.p.flagAllDL !== '1' && (
            <>
              <div className="section-h">Đại lý áp dụng ({selected.pSpecs.length})</div>
              <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>{selected.pSpecs.map((s, i) => <span key={i} className="pill">{s.dlCode}</span>)}</div>
            </>
          )}
        </DetailDrawer>
      )}
    </>
  )
}

function PromoCreateModal({ onClose, onSaved }) {
  const [hdr, setHdr] = useState({
    PrProgramCode: `PRM-${Date.now().toString().slice(-5)}`,
    PrProgramName: '',
    EffDateStart: todayIso(),
    EffDateEnd: '2027-12-31',
    FlagAllDL: '1',
    FlagActive: '1',
    Remark: ''
  })
  const [dtls, setDtls] = useState([
    { CardType: 'G', Qty: 2, Unit: 'Lần' },
    { CardType: 'P', Qty: 4, Unit: 'Lần' }
  ])
  const [specs, setSpecs] = useState([])
  const [showPickDl, setShowPickDl] = useState(false)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      await api.promoSave({
        Mst_PromotionProgram: hdr,
        Lst_Mst_PromotionProgramDtl: dtls.filter(d => d.CardType).map(d => ({ CardType: d.CardType, Qty: Number(d.Qty) || 0, Unit: d.Unit || 'Lần' })),
        Lst_Mst_PromotionProgramSpec: hdr.FlagAllDL === '1' ? [] : specs.map(dl => ({ DLCode: dl }))
      })
      onSaved(hdr.PrProgramCode)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Chương trình Ưu đãi đa dòng"
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="promo-form" id="btn-submit-promo" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Chương trình'}</button>
        </>
      }
    >
      <form id="promo-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Mã chương trình *</label><input id="pr-code" value={hdr.PrProgramCode} onChange={e => setHdr({ ...hdr, PrProgramCode: e.target.value })} required /></div>
          <div><label>Tên chương trình *</label><input id="pr-name" value={hdr.PrProgramName} onChange={e => setHdr({ ...hdr, PrProgramName: e.target.value })} placeholder="Tặng rửa xe & kiểm tra miễn phí" required /></div>
          <div><label>Hiệu lực từ *</label><input type="date" value={hdr.EffDateStart} onChange={e => setHdr({ ...hdr, EffDateStart: e.target.value })} required /></div>
          <div><label>Hiệu lực đến *</label><input type="date" value={hdr.EffDateEnd} onChange={e => setHdr({ ...hdr, EffDateEnd: e.target.value })} required /></div>
          <div>
            <label>Phạm vi đại lý</label>
            <select value={hdr.FlagAllDL} onChange={e => setHdr({ ...hdr, FlagAllDL: e.target.value })}>
              <option value="1">Áp dụng tất cả đại lý</option>
              <option value="0">Chỉ đại lý chỉ định</option>
            </select>
          </div>
          <div><label>Ghi chú</label><input value={hdr.Remark} onChange={e => setHdr({ ...hdr, Remark: e.target.value })} /></div>
        </div>

        <div className="section-h">
          <span>Định mức theo Hạng thẻ</span>
          <button type="button" className="btn ghost xs" onClick={() => setDtls(p => [...p, { CardType: 'S', Qty: 1, Unit: 'Lần' }])}>+ Thêm dòng hạng</button>
        </div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Hạng thẻ</th><th>Số lượng</th><th>Đơn vị tính</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
            <tbody>
              {dtls.map((d, i) => (
                <tr key={i}>
                  <td>
                    <select value={d.CardType} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, CardType: e.target.value } : x))}>
                      <option value="I">I — Tiêu chuẩn</option><option value="N">N — Xe mới</option><option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
                    </select>
                  </td>
                  <td><input type="number" value={d.Qty} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, Qty: e.target.value } : x))} /></td>
                  <td><input value={d.Unit} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, Unit: e.target.value } : x))} /></td>
                  <td><button type="button" className="btn danger xs" disabled={dtls.length <= 1} onClick={() => setDtls(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {hdr.FlagAllDL === '0' && (
          <div>
            <div className="row" style={{ marginBottom: 6 }}>
              <label style={{ margin: 0 }}>Đại lý áp dụng ({specs.length})</label>
              <button type="button" className="btn ghost xs" onClick={() => setShowPickDl(true)}>+ Chọn Đại lý</button>
            </div>
            <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>
              {specs.map(dl => <span key={dl} className="pill">{dl}</span>)}
            </div>
          </div>
        )}
      </form>
      {showPickDl && (
        <PopupPickerModal
          type="dealer"
          multi
          onClose={() => setShowPickDl(false)}
          onSelect={(arr) => setSpecs(prev => Array.from(new Set([...prev, ...arr.map(x => getPropCI(x, 'dlcpCode')).filter(Boolean)])))}
        />
      )}
    </Modal>
  )
}

/* ============================================================================
   TAB 2: Chương trình Tặng Voucher Xe mới
   ============================================================================ */
function VoucherNewCarTab({ flash }) {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [filter, setFilter] = useState({ KeyWord: '', PrmVoucherStatus: '', CreateDTimeUTCFrom: '' })
  const [loading, setLoading] = useState(false)
  const [showCreate, setShowCreate] = useState(false)
  const [detail, setDetail] = useState(null)

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const clean = { Ft_PageIndex: 0, Ft_PageSize: 50 }
      for (const [k, v] of Object.entries(f)) if (v) clean[k] = v
      const r = await api.prmVoucherNewCarGet(clean)
      setRows(r.lst_Prm_VoucherNewCar || [])
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [])

  useVinaPageExport({
    label: 'CT Tặng Voucher Xe mới',
    onExcel: () => api.exportTableXlsx({
      title: 'CHƯƠNG TRÌNH TẶNG VOUCHER XE MỚI',
      sheetName: 'VoucherXeMoi',
      fileName: 'ct-voucher-xe-moi.xlsx',
      columns: [
        { header: 'Mã CT', key: 'prmVoucherCode', width: 18 },
        { header: 'Tên chương trình', key: 'prmVoucherName', width: 32 },
        { header: 'Bắt đầu', key: 'effDateStart', width: 14 },
        { header: 'Kết thúc', key: 'effDateEnd', width: 14 },
        { header: 'Điểm chung', key: 'pointVoucherAllModel', width: 14, align: 'right' },
        { header: 'Trạng thái', key: 'prmVoucherStatus', width: 14 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'CHƯƠNG TRÌNH TẶNG VOUCHER XE MỚI',
      subtitle: `${rows.length} chương trình`,
      fileName: 'ct-voucher-xe-moi.pdf',
      columns: [
        { header: 'Mã CT', key: 'prmVoucherCode', width: 16 },
        { header: 'Tên chương trình', key: 'prmVoucherName', width: 32 },
        { header: 'Từ ngày', key: 'effDateStart', width: 14 },
        { header: 'Đến ngày', key: 'effDateEnd', width: 14 },
        { header: 'Trạng thái', key: 'prmVoucherStatus', width: 14 }
      ],
      rows
    })
  }, [rows])

  const openDetail = async (code) => {
    try {
      const r = await api.prmVoucherNewCarByCode(code)
      setDetail(r.data)
    } catch (e) { flash(false, e.message) }
  }

  const act = async (code, type) => {
    try {
      if (type === 'approve') await api.prmVoucherNewCarApprove({ PrmVoucherCode: code })
      else if (type === 'finish') await api.prmVoucherNewCarFinish({ PrmVoucherCode: code })
      else await api.prmVoucherNewCarCancel({ PrmVoucherCode: code })
      flash(true, `Đã xử lý CT Voucher ${code}!`)
      setDetail(null)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <CollapsibleFilterBar
        title="Điều kiện tra cứu CT tặng Voucher xe mới"
        activeCount={Object.values(filter).filter(Boolean).length}
        onSearch={() => load(filter)}
        onReset={() => { const nf = { KeyWord: '', PrmVoucherStatus: '', CreateDTimeUTCFrom: '' }; setFilter(nf); load(nf) }}
        headerActions={
          <button type="button" id="btn-new-voucher-car" className="btn xs" onClick={() => setShowCreate(true)}>+ Tạo CT Voucher Xe mới</button>
        }
      >
        <div><label>Ngày tạo từ</label><input type="date" value={filter.CreateDTimeUTCFrom} onChange={e => setFilter({ ...filter, CreateDTimeUTCFrom: e.target.value })} /></div>
        <div><label>Mã / Tên chương trình</label><input value={filter.KeyWord} onChange={e => setFilter({ ...filter, KeyWord: e.target.value })} placeholder="PRM-VNC-..." /></div>
        <div>
          <label>Trạng thái CT</label>
          <select value={filter.PrmVoucherStatus} onChange={e => setFilter({ ...filter, PrmVoucherStatus: e.target.value })}>
            <option value="">Tất cả</option>
            <option value="PENDING">Chờ duyệt</option>
            <option value="APPROVE">Đã duyệt</option>
            <option value="FINISH">Hoàn tất</option>
            <option value="CANCEL">Đã hủy</option>
          </select>
        </div>
      </CollapsibleFilterBar>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead><tr><th>Mã CT</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Phạm vi / Điểm</th><th>Ngày duyệt</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <SkeletonRows cols={7} rows={4} />}
            {!loading && rows.map(r => (
              <tr key={r.prmVoucherCode} className="clickable" data-no-row-detail="true" onClick={() => nav(`/promotions/${encodeURIComponent(r.prmVoucherCode)}`)}>
                <td><button type="button" className="code-link" onClick={e => { e.stopPropagation(); nav(`/promotions/${encodeURIComponent(r.prmVoucherCode)}`) }}>{r.prmVoucherCode}</button></td>
                <td><b>{r.prmVoucherName}</b></td>
                <td className="mono" style={{ fontSize: 12 }}>{fmtDate(r.effDateStart)} → {r.effDateEnd ? fmtDate(r.effDateEnd) : '∞'}</td>
                <td className="tnum">{r.flagAllModel === '1' ? `${fmtNum(r.pointVoucherAllModel)} điểm (Tất cả Model)` : 'Theo từng Model xe'}</td>
                <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(r.apprDTimeUTC || r.finishDTimeUTC)}</td>
                <td><StatusBadge value={r.prmVoucherStatus} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row" style={{ gap: 4 }}>
                    {r.prmVoucherStatus === 'PENDING' && <button type="button" className="btn info xs" onClick={() => act(r.prmVoucherCode, 'approve')}>Duyệt</button>}
                    {r.prmVoucherStatus === 'APPROVE' && <button type="button" className="btn success xs" onClick={() => act(r.prmVoucherCode, 'finish')}>Hoàn tất</button>}
                    {(r.prmVoucherStatus === 'PENDING' || r.prmVoucherStatus === 'APPROVE') && <button type="button" className="btn gray xs" onClick={() => act(r.prmVoucherCode, 'cancel')}>Hủy</button>}
                  </div>
                </td>
              </tr>
            ))}
            {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Chưa có chương trình Voucher xe mới.</td></tr>}
          </tbody>
        </table>
      </div>

      {showCreate && (
        <VoucherNewCarCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(approved) => {
            setShowCreate(false)
            flash(true, `Đã ${approved ? 'Lưu và Duyệt' : 'Lưu'} CT Voucher xe mới thành công!`)
            load(filter)
          }}
        />
      )}

      {detail && (
        <DetailDrawer
          title={`Chi tiết CT Voucher Xe mới — ${detail.prm_VoucherNewCar?.prmVoucherCode}`}
          subtitle={detail.prm_VoucherNewCar?.prmVoucherName}
          narrow
          onClose={() => setDetail(null)}
          headerExtra={
            <div className="row" style={{ gap: 6 }}>
              {detail.prm_VoucherNewCar?.prmVoucherStatus === 'PENDING' && (
                <button type="button" className="btn info sm" onClick={() => act(detail.prm_VoucherNewCar.prmVoucherCode, 'approve')}>Duyệt chương trình</button>
              )}
              {detail.prm_VoucherNewCar?.prmVoucherStatus === 'APPROVE' && (
                <button type="button" className="btn success sm" onClick={() => act(detail.prm_VoucherNewCar.prmVoucherCode, 'finish')}>Hoàn tất hiệu lực</button>
              )}
            </div>
          }
        >
          <WorkflowStepper steps={PRM_STEPS} currentIdx={prmStepIndex(detail.prm_VoucherNewCar?.prmVoucherStatus)} />
          <div className="dl">
            <div className="dl-item"><span className="k">Mã chương trình</span><span className="v mono">{detail.prm_VoucherNewCar?.prmVoucherCode}</span></div>
            <div className="dl-item"><span className="k">Tên chương trình</span><span className="v">{detail.prm_VoucherNewCar?.prmVoucherName}</span></div>
            <div className="dl-item"><span className="k">Hiệu lực</span><span className="v mono">{fmtDate(detail.prm_VoucherNewCar?.effDateStart)} → {detail.prm_VoucherNewCar?.effDateEnd ? fmtDate(detail.prm_VoucherNewCar?.effDateEnd) : '∞'}</span></div>
            <div className="dl-item"><span className="k">Giới hạn từ ngày giao xe</span><span className="v">{detail.prm_VoucherNewCar?.qtyDayLimitFDlvDate} ngày</span></div>
            <div className="dl-item"><span className="k">Thời hạn Voucher</span><span className="v">{detail.prm_VoucherNewCar?.validityPeriod} tháng</span></div>
            <div className="dl-item"><span className="k">Phạm vi Model</span><span className="v">{detail.prm_VoucherNewCar?.flagAllModel === '1' ? 'Tất cả Model' : 'Theo dòng xe chỉ định'}</span></div>
          </div>

          <div className="section-h">Chi tiết định mức Voucher theo Model ({(detail.lst_Prm_VoucherNewCarDtl || []).length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>STT</th><th>Model áp dụng</th><th className="right">Điểm tặng xe mới</th><th className="right">Dùng tối đa/lần DV</th><th>Mô tả</th></tr></thead>
              <tbody>
                {(detail.lst_Prm_VoucherNewCarDtl || []).map((d, i) => {
                  const spec = (detail.lst_Prm_VoucherNewCarSpec || []).find(s => s.idx === d.idx)
                  return (
                    <tr key={i}>
                      <td>{d.idx}</td>
                      <td className="mono">{spec?.modelCode || 'Tất cả Model'}</td>
                      <td className="right tnum"><b>{fmtNum(d.pointVoucher)}</b></td>
                      <td className="right tnum">{fmtNum(d.pointUseLimit)}</td>
                      <td>{d.remark || '—'}</td>
                    </tr>
                  )
                })}
                {(detail.lst_Prm_VoucherNewCarDtl || []).length === 0 && (
                  <tr><td colSpan={5} className="center muted">Áp dụng chung toàn bộ Model: {fmtNum(detail.prm_VoucherNewCar?.pointVoucherAllModel)} điểm (tối đa {fmtNum(detail.prm_VoucherNewCar?.pointUseLimitAllModel)} điểm/lần).</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}
    </>
  )
}

function VoucherNewCarCreateModal({ onClose, onSaved }) {
  const [hdr, setHdr] = useState({
    PrmVoucherCode: `PRM-VNC-${Date.now().toString().slice(-5)}`,
    PrmVoucherName: '',
    EffDateStart: todayIso(),
    EffDateEnd: '2027-12-31',
    FlagAllModel: '0',
    PointVoucherAllModel: 1000,
    PointUseLimitAllModel: 500,
    ValidityPeriod: 12,
    QtyDayLimitFDlvDate: 30,
    Remark: ''
  })
  const [modelRows, setModelRows] = useState([
    { ModelCode: 'SU2ID-CKD', PointVoucher: 1500, PointUseLimit: 500, Remark: 'Ưu đãi Creta thế hệ mới' }
  ])
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (approveAfter) => {
    setErr('')
    if (!hdr.PrmVoucherName.trim()) return setErr('Vui lòng nhập Tên chương trình.')
    if (hdr.FlagAllModel === '0' && modelRows.some(r => !r.ModelCode.trim() || Number(r.PointVoucher) <= 0 || Number(r.PointUseLimit) <= 0 || Number(r.PointUseLimit) > Number(r.PointVoucher))) {
      return setErr('Mỗi dòng chi tiết cần chọn Model áp dụng, Điểm tặng > 0 và Điểm dùng tối đa <= Điểm tặng.')
    }
    setSaving(true)
    try {
      const dtlList = hdr.FlagAllModel === '1'
        ? []
        : modelRows.map((r, i) => ({
          Idx: i + 1,
          PointVoucher: Number(r.PointVoucher) || 0,
          PointUseLimit: Number(r.PointUseLimit) || 0,
          Remark: r.Remark || ''
        }))
      const specList = hdr.FlagAllModel === '1'
        ? []
        : modelRows.map((r, i) => ({ Idx: i + 1, ModelCode: r.ModelCode.trim() }))

      await api.prmVoucherNewCarSave({
        Prm_VoucherNewCar: {
          ...hdr,
          QtyDayLimitFDlvDate: hdr.QtyDayLimitFDlvDate === '' ? 30 : Number(hdr.QtyDayLimitFDlvDate),
          ValidityPeriod: hdr.ValidityPeriod === '' ? 12 : Number(hdr.ValidityPeriod),
          PointVoucherAllModel: Number(hdr.PointVoucherAllModel) || 0,
          PointUseLimitAllModel: Number(hdr.PointUseLimitAllModel) || 0,
        },
        Lst_Prm_VoucherNewCarDtl: dtlList,
        Lst_Prm_VoucherNewCarSpec: specList
      })
      if (approveAfter) {
        await api.prmVoucherNewCarApprove({ PrmVoucherCode: hdr.PrmVoucherCode })
      }
      onSaved(approveAfter)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Chương trình tặng Voucher Xe mới"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" className="btn ghost" disabled={saving} onClick={() => submit(false)}>Lưu nháp</button>
          <button type="button" className="btn" disabled={saving} onClick={() => submit(true)}>{saving ? 'Đang lưu...' : 'Lưu và Duyệt'}</button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="form-grid">
        <div><label>Mã chương trình *</label><input value={hdr.PrmVoucherCode} onChange={e => setHdr({ ...hdr, PrmVoucherCode: e.target.value })} required /></div>
        <div><label>Tên chương trình *</label><input value={hdr.PrmVoucherName} onChange={e => setHdr({ ...hdr, PrmVoucherName: e.target.value })} placeholder="Tặng Voucher bảo dưỡng xe mới" required /></div>
        <div><label>Ngày giới hạn từ ngày giao xe *</label><input type="number" value={hdr.QtyDayLimitFDlvDate} onChange={e => setHdr({ ...hdr, QtyDayLimitFDlvDate: e.target.value })} /></div>
        <div><label>Hiệu lực từ *</label><input type="date" value={hdr.EffDateStart} onChange={e => setHdr({ ...hdr, EffDateStart: e.target.value })} required /></div>
        <div><label>Hiệu lực đến *</label><input type="date" value={hdr.EffDateEnd} onChange={e => setHdr({ ...hdr, EffDateEnd: e.target.value })} required /></div>
        <div><label>Thời hạn Voucher (tháng) *</label><input type="number" min="1" value={hdr.ValidityPeriod} onChange={e => setHdr({ ...hdr, ValidityPeriod: e.target.value })} /></div>
      </div>

      <div className="row" style={{ marginBottom: 12, gap: 16 }}>
        <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
          <input type="checkbox" checked={hdr.FlagAllModel === '1'} onChange={e => setHdr({ ...hdr, FlagAllModel: e.target.checked ? '1' : '0' })} />
          <span>Áp dụng tất cả Model xe</span>
        </label>
      </div>

      {hdr.FlagAllModel === '1' ? (
        <div className="form-grid">
          <div><label>Điểm tặng xe mới (Tất cả Model) *</label><input type="number" value={hdr.PointVoucherAllModel} onChange={e => setHdr({ ...hdr, PointVoucherAllModel: e.target.value })} /></div>
          <div><label>Điểm sử dụng tối đa / lần dịch vụ *</label><input type="number" value={hdr.PointUseLimitAllModel} onChange={e => setHdr({ ...hdr, PointUseLimitAllModel: e.target.value })} /></div>
        </div>
      ) : (
        <div>
          <div className="section-h">
            <span>Chi tiết Model áp dụng &amp; định mức Voucher ({modelRows.length} dòng)</span>
            <button
              type="button"
              className="btn ghost xs"
              onClick={() => setModelRows(p => [...p, { ModelCode: '', PointVoucher: 1000, PointUseLimit: 500, Remark: '' }])}
            >
              + Thêm Model
            </button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Model áp dụng *</th><th>Điểm tặng xe mới *</th><th>Điểm dùng tối đa/lần *</th><th>Mô tả</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
              <tbody>
                {modelRows.map((row, idx) => (
                  <tr key={idx}>
                    <td style={{ minWidth: 210 }}>
                      <PickerField
                        type="carModel"
                        value={row.ModelCode}
                        onChange={v => setModelRows(p => p.map((x, i) => i === idx ? { ...x, ModelCode: v } : x))}
                      />
                    </td>
                    <td><input type="number" value={row.PointVoucher} onChange={e => setModelRows(p => p.map((x, i) => i === idx ? { ...x, PointVoucher: e.target.value } : x))} /></td>
                    <td><input type="number" value={row.PointUseLimit} onChange={e => setModelRows(p => p.map((x, i) => i === idx ? { ...x, PointUseLimit: e.target.value } : x))} /></td>
                    <td><input value={row.Remark} onChange={e => setModelRows(p => p.map((x, i) => i === idx ? { ...x, Remark: e.target.value } : x))} placeholder="Ghi chú dòng xe" /></td>
                    <td>
                      <button type="button" className="btn danger xs" disabled={modelRows.length <= 1} onClick={() => setModelRows(p => p.filter((_, i) => i !== idx))}>×</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </Modal>
  )
}

/* ============================================================================
   TAB 3: CT Tặng điểm xe mới — Đầy đủ Model detail & Approval
   ============================================================================ */
export function CarNewPointsTab({ flash }) {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [filter, setFilter] = useState({ KeyWord: '', DLCPCode: '', PRMCNStatus: '', CreateDTimeUTCFrom: '' })
  const [loading, setLoading] = useState(false)
  const [showCreate, setShowCreate] = useState(false)
  const [detail, setDetail] = useState(null)

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const clean = { Ft_PageIndex: 0, Ft_PageSize: 50 }
      for (const [k, v] of Object.entries(f)) if (v) clean[k] = v
      const r = await api.prmCarNewGet(clean)
      setRows(r.lst_Prm_CarNew || [])
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [])

  useVinaPageExport({
    label: 'CT Tặng Điểm Xe mới',
    onExcel: () => api.exportTableXlsx({
      title: 'CHƯƠNG TRÌNH TẶNG ĐIỂM XE MỚI',
      sheetName: 'DiemXeMoi',
      fileName: 'ct-diem-xe-moi.xlsx',
      columns: [
        { header: 'Đại lý', key: 'dlcpCode', width: 12 },
        { header: 'Mã CT', key: 'prmcnCode', width: 16 },
        { header: 'Tên chương trình', key: 'prmcnName', width: 32 },
        { header: 'Từ ngày', key: 'effDateStart', width: 14 },
        { header: 'Đến ngày', key: 'effDateEnd', width: 14 },
        { header: 'Điểm chung', key: 'pointValAllModel', width: 14, align: 'right' },
        { header: 'Trạng thái', key: 'prmcnStatus', width: 14 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'CHƯƠNG TRÌNH TẶNG ĐIỂM XE MỚI',
      subtitle: `${rows.length} chương trình`,
      fileName: 'ct-diem-xe-moi.pdf',
      columns: [
        { header: 'ĐL', key: 'dlcpCode', width: 10 },
        { header: 'Mã CT', key: 'prmcnCode', width: 16 },
        { header: 'Tên chương trình', key: 'prmcnName', width: 32 },
        { header: 'Từ ngày', key: 'effDateStart', width: 14 },
        { header: 'Trạng thái', key: 'prmcnStatus', width: 14 }
      ],
      rows
    })
  }, [rows])

  const openDetail = async (codeSys) => {
    try {
      const r = await api.prmCarNewByCode(codeSys)
      setDetail(r.data)
    } catch (e) { flash(false, e.message) }
  }

  const act = async (codeSys, type) => {
    try {
      if (type === 'approve') await api.prmCarNewApprove({ PRMCNCodeSys: codeSys })
      else if (type === 'finish') await api.prmCarNewFinish({ PRMCNCodeSys: codeSys })
      else await api.prmCarNewCancel({ PRMCNCodeSys: codeSys })
      flash(true, `Đã xử lý CT tặng điểm xe mới ${codeSys}!`)
      setDetail(null)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <CollapsibleFilterBar
        title="Điều kiện tra cứu CT tặng điểm xe mới"
        activeCount={Object.values(filter).filter(Boolean).length}
        onSearch={() => load(filter)}
        onReset={() => { const nf = { KeyWord: '', DLCPCode: '', PRMCNStatus: '', CreateDTimeUTCFrom: '' }; setFilter(nf); load(nf) }}
        headerActions={
          <button type="button" id="btn-new-car-points" className="btn xs" onClick={() => setShowCreate(true)}>+ Tạo CT Tặng điểm xe mới</button>
        }
      >
        <div><label>Ngày tạo từ</label><input type="date" value={filter.CreateDTimeUTCFrom} onChange={e => setFilter({ ...filter, CreateDTimeUTCFrom: e.target.value })} /></div>
        <PickerField label="Đại lý áp dụng" type="dealer" value={filter.DLCPCode} onChange={v => setFilter({ ...filter, DLCPCode: v })} />
        <div><label>Mã / Tên chương trình</label><input value={filter.KeyWord} onChange={e => setFilter({ ...filter, KeyWord: e.target.value })} placeholder="PRMCN..." /></div>
        <div>
          <label>Trạng thái CT</label>
          <select value={filter.PRMCNStatus} onChange={e => setFilter({ ...filter, PRMCNStatus: e.target.value })}>
            <option value="">Tất cả</option>
            <option value="PENDING">Chờ duyệt</option>
            <option value="APPROVE">Đã duyệt</option>
            <option value="FINISH">Hoàn tất</option>
            <option value="CANCEL">Đã hủy</option>
          </select>
        </div>
      </CollapsibleFilterBar>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead><tr><th>Đại lý</th><th>Mã CT</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Điểm / Model</th><th>Ngày duyệt</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {loading && <SkeletonRows cols={8} rows={4} />}
            {!loading && rows.map(r => (
              <tr key={r.prmcnCodeSys} className="clickable" data-no-row-detail="true" onClick={() => nav(`/promotions/${encodeURIComponent(r.prmcnCodeSys)}`)}>
                <td className="mono">{r.dlcpCode}</td>
                <td><button type="button" className="code-link" onClick={e => { e.stopPropagation(); nav(`/promotions/${encodeURIComponent(r.prmcnCodeSys)}`) }}>{r.prmcnCode || r.prmcnCodeSys}</button></td>
                <td><b>{r.prmcnName}</b></td>
                <td className="mono" style={{ fontSize: 12 }}>{fmtDate(r.effDateStart)} → {r.effDateEnd ? fmtDate(r.effDateEnd) : '∞'}</td>
                <td className="tnum">{r.flagAllModel === '1' ? `${fmtNum(r.pointValAllModel)} điểm (Tất cả Model)` : 'Theo từng Model xe'}</td>
                <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(r.apprDTimeUTC || r.finishDTimeUTC)}</td>
                <td><StatusBadge value={r.prmcnStatus} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row" style={{ gap: 4 }}>
                    {r.prmcnStatus === 'PENDING' && <button type="button" className="btn info xs" onClick={() => act(r.prmcnCodeSys, 'approve')}>Duyệt</button>}
                    {r.prmcnStatus === 'APPROVE' && <button type="button" className="btn success xs" onClick={() => act(r.prmcnCodeSys, 'finish')}>Hoàn tất</button>}
                    {(r.prmcnStatus === 'PENDING' || r.prmcnStatus === 'APPROVE') && <button type="button" className="btn gray xs" onClick={() => act(r.prmcnCodeSys, 'cancel')}>Hủy</button>}
                  </div>
                </td>
              </tr>
            ))}
            {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có chương trình tặng điểm xe mới.</td></tr>}
          </tbody>
        </table>
      </div>

      {showCreate && (
        <CarNewCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(approved) => {
            setShowCreate(false)
            flash(true, `Đã ${approved ? 'Lưu và Duyệt' : 'Lưu'} CT Tặng điểm xe mới thành công!`)
            load(filter)
          }}
        />
      )}

      {detail && (
        <DetailDrawer
          title={`Chi tiết CT Tặng điểm Xe mới — ${detail.prm_CarNew?.prmcnCode || detail.prm_CarNew?.prmcnCodeSys}`}
          subtitle={detail.prm_CarNew?.prmcnName}
          narrow
          onClose={() => setDetail(null)}
          headerExtra={
            <div className="row" style={{ gap: 6 }}>
              {detail.prm_CarNew?.prmcnStatus === 'PENDING' && (
                <button type="button" className="btn info sm" onClick={() => act(detail.prm_CarNew.prmcnCodeSys, 'approve')}>Duyệt chương trình</button>
              )}
              {detail.prm_CarNew?.prmcnStatus === 'APPROVE' && (
                <button type="button" className="btn success sm" onClick={() => act(detail.prm_CarNew.prmcnCodeSys, 'finish')}>Hoàn tất hiệu lực</button>
              )}
            </div>
          }
        >
          <WorkflowStepper steps={PRM_STEPS} currentIdx={prmStepIndex(detail.prm_CarNew?.prmcnStatus)} />
          <div className="dl">
            <div className="dl-item"><span className="k">Mã chương trình</span><span className="v mono">{detail.prm_CarNew?.prmcnCode}</span></div>
            <div className="dl-item"><span className="k">Đại lý áp dụng</span><span className="v mono">{detail.prm_CarNew?.dlcpCode}</span></div>
            <div className="dl-item"><span className="k">Tên chương trình</span><span className="v">{detail.prm_CarNew?.prmcnName}</span></div>
            <div className="dl-item"><span className="k">Hiệu lực</span><span className="v mono">{fmtDate(detail.prm_CarNew?.effDateStart)} → {detail.prm_CarNew?.effDateEnd ? fmtDate(detail.prm_CarNew?.effDateEnd) : '∞'}</span></div>
          </div>

          <div className="section-h">Chi tiết điểm tặng theo Model ({(detail.lst_Prm_CarNewDtl || []).length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>STT</th><th>Model áp dụng</th><th className="right">Điểm tặng xe mới</th><th>Mô tả</th></tr></thead>
              <tbody>
                {(detail.lst_Prm_CarNewDtl || []).map((d, i) => {
                  const spec = (detail.lst_Prm_CarNewSpec || []).find(s => s.idx === d.idx)
                  return (
                    <tr key={i}>
                      <td>{d.idx}</td>
                      <td className="mono">{spec?.modelCode || 'Tất cả Model'}</td>
                      <td className="right tnum"><b>{fmtNum(d.pointVal)}</b></td>
                      <td>{d.remark || '—'}</td>
                    </tr>
                  )
                })}
                {(detail.lst_Prm_CarNewDtl || []).length === 0 && (
                  <tr><td colSpan={4} className="center muted">Áp dụng chung toàn bộ Model: {fmtNum(detail.prm_CarNew?.pointValAllModel)} điểm.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}
    </>
  )
}

function CarNewCreateModal({ onClose, onSaved }) {
  const [hdr, setHdr] = useState({
    PRMCNCodeSys: `PRMCN.${Date.now().toString().slice(-6)}`,
    PRMCNCode: `CT-XM-${Date.now().toString().slice(-4)}`,
    PRMCNName: '',
    DLCPCode: 'DL001',
    EffDateStart: todayIso(),
    EffDateEnd: '2027-12-31',
    FlagAllModel: '0',
    PointValAllModel: 1000,
    Remark: ''
  })
  const [modelRows, setModelRows] = useState([
    { ModelCode: 'SU2ID-CKD', PointVal: 1200, Remark: 'Tặng điểm mua mới Creta' }
  ])
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (approveAfter) => {
    setErr('')
    if (!hdr.PRMCNName.trim()) return setErr('Vui lòng nhập Tên chương trình.')
    if (hdr.FlagAllModel === '0' && modelRows.some(r => !r.ModelCode.trim() || Number(r.PointVal) <= 0)) {
      return setErr('Mỗi dòng chi tiết cần chọn Model áp dụng và Điểm tặng > 0.')
    }
    setSaving(true)
    try {
      const dtlList = hdr.FlagAllModel === '1'
        ? []
        : modelRows.map((r, i) => ({ Idx: i + 1, PointVal: Number(r.PointVal) || 0, Remark: r.Remark || '' }))
      const specList = hdr.FlagAllModel === '1'
        ? []
        : modelRows.map((r, i) => ({ Idx: i + 1, ModelCode: r.ModelCode.trim() }))

      const r = await api.prmCarNewSave({
        Prm_CarNew: { ...hdr, PointValAllModel: Number(hdr.PointValAllModel) || 0 },
        Lst_Prm_CarNewDtl: dtlList,
        Lst_Prm_CarNewSpec: specList
      })
      const codeSys = r.data?.prmcnCodeSys || hdr.PRMCNCodeSys
      if (approveAfter) await api.prmCarNewApprove({ PRMCNCodeSys: codeSys })
      onSaved(approveAfter)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Chương trình Tặng điểm xe mới"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" className="btn ghost" disabled={saving} onClick={() => submit(false)}>Lưu nháp</button>
          <button type="button" className="btn" disabled={saving} onClick={() => submit(true)}>{saving ? 'Đang lưu...' : 'Lưu và Duyệt'}</button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="form-grid">
        <div><label>Mã chương trình *</label><input value={hdr.PRMCNCode} onChange={e => setHdr({ ...hdr, PRMCNCode: e.target.value })} required /></div>
        <div><label>Tên chương trình *</label><input value={hdr.PRMCNName} onChange={e => setHdr({ ...hdr, PRMCNName: e.target.value })} required /></div>
        <PickerField label="Đại lý áp dụng" type="dealer" value={hdr.DLCPCode} onChange={v => setHdr({ ...hdr, DLCPCode: v })} />
        <div><label>Hiệu lực từ *</label><input type="date" value={hdr.EffDateStart} onChange={e => setHdr({ ...hdr, EffDateStart: e.target.value })} /></div>
        <div><label>Hiệu lực đến *</label><input type="date" value={hdr.EffDateEnd} onChange={e => setHdr({ ...hdr, EffDateEnd: e.target.value })} /></div>
      </div>

      <div className="row" style={{ marginBottom: 12 }}>
        <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
          <input type="checkbox" checked={hdr.FlagAllModel === '1'} onChange={e => setHdr({ ...hdr, FlagAllModel: e.target.checked ? '1' : '0' })} />
          <span>Áp dụng tất cả Model xe</span>
        </label>
      </div>

      {hdr.FlagAllModel === '1' ? (
        <div className="form-grid">
          <div><label>Điểm tặng (Tất cả Model) *</label><input type="number" value={hdr.PointValAllModel} onChange={e => setHdr({ ...hdr, PointValAllModel: e.target.value })} /></div>
        </div>
      ) : (
        <div>
          <div className="section-h">
            <span>Chi tiết Model áp dụng &amp; điểm tặng ({modelRows.length} dòng)</span>
            <button type="button" className="btn ghost xs" onClick={() => setModelRows(p => [...p, { ModelCode: '', PointVal: 1000, Remark: '' }])}>+ Thêm Model</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Model áp dụng *</th><th>Điểm tặng xe mới *</th><th>Mô tả</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
              <tbody>
                {modelRows.map((row, idx) => (
                  <tr key={idx}>
                    <td style={{ minWidth: 210 }}>
                      <PickerField
                        type="carModel"
                        value={row.ModelCode}
                        onChange={v => setModelRows(p => p.map((x, i) => i === idx ? { ...x, ModelCode: v } : x))}
                      />
                    </td>
                    <td><input type="number" value={row.PointVal} onChange={e => setModelRows(p => p.map((x, i) => i === idx ? { ...x, PointVal: e.target.value } : x))} /></td>
                    <td><input value={row.Remark} onChange={e => setModelRows(p => p.map((x, i) => i === idx ? { ...x, Remark: e.target.value } : x))} /></td>
                    <td><button type="button" className="btn danger xs" disabled={modelRows.length <= 1} onClick={() => setModelRows(p => p.filter((_, i) => i !== idx))}>×</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </Modal>
  )
}

/* ============================================================================
   TAB 4: Voucher Hội viên
   ============================================================================ */
function MemberVoucherTab({ flash }) {
  const [vouchers, setVouchers] = useState([])
  const [txs, setTxs] = useState([])
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [showIssue, setShowIssue] = useState(false)
  const [showBatchIssue, setShowBatchIssue] = useState(false)
  const [printVc, setPrintVc] = useState(null)

  const load = async (kw = q) => {
    try {
      const [v, t] = await Promise.all([api.memberVoucherList({ Q: kw }), api.memberVoucherTxSearch({})])
      setVouchers(v.items || []); setTxs(t.items || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load('') }, [])

  useVinaPageExport({
    label: 'Quản lý Voucher Hội viên',
    onExcel: () => api.exportTableXlsx({
      title: 'DANH SÁCH E-VOUCHER HỘI VIÊN',
      sheetName: 'VoucherHoiVien',
      fileName: 'voucher-hoi-vien.xlsx',
      columns: [
        { header: 'Mã Voucher', key: 'voucherNo', width: 18 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Tên hội viên', key: 'memberName', width: 24 },
        { header: 'Tổng điểm', key: 'pointVCTotal', width: 14, align: 'right' },
        { header: 'Còn lại', key: 'pointVCRemain', width: 14, align: 'right' },
        { header: 'Giới hạn/lần', key: 'pointVCLimit', width: 14, align: 'right' },
        { header: 'Hết hạn', key: 'pointExpireDate', width: 14 },
        { header: 'Trạng thái', key: 'voucherStatus', width: 14 }
      ],
      rows: vouchers
    }),
    onPdf: () => api.exportTablePdf({
      title: 'DANH SÁCH E-VOUCHER HỘI VIÊN',
      subtitle: `${vouchers.length} E-Voucher · ${txs.length} giao dịch sử dụng`,
      fileName: 'voucher-hoi-vien.pdf',
      columns: [
        { header: 'Mã Voucher', key: 'voucherNo', width: 18 },
        { header: 'Hội viên', key: 'memberName', width: 24 },
        { header: 'Tổng điểm', key: 'pointVCTotal', width: 14, align: 'right' },
        { header: 'Còn lại', key: 'pointVCRemain', width: 14, align: 'right' },
        { header: 'Hết hạn', key: 'pointExpireDate', width: 14 },
        { header: 'Trạng thái', key: 'voucherStatus', width: 14 }
      ],
      rows: vouchers
    })
  }, [vouchers, txs.length])

  const pagedVouchers = useMemo(() => vouchers.slice((page - 1) * pageSize, page * pageSize), [vouchers, page, pageSize])

  return (
    <>
      <CollapsibleFilterBar
        title="Bộ lọc Voucher hội viên"
        activeCount={q ? 1 : 0}
        onSearch={() => { setPage(1); load(q) }}
        onReset={() => { setQ(''); setPage(1); load('') }}
        headerActions={
          <div className="row" style={{ gap: 6 }}>
            <button type="button" className="btn ghost xs" onClick={() => setShowBatchIssue(true)}>+ Phát hành Lô Voucher</button>
            <button type="button" className="btn xs" onClick={() => setShowIssue(true)}>+ Phát hành Voucher lẻ</button>
          </div>
        }
      >
        <div><label>Mã Voucher / Mã hội viên</label><input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(q)} placeholder="VC-XM-..." /></div>
      </CollapsibleFilterBar>

      <div className="table-wrap" style={{ marginBottom: 16 }}>
        <table>
          <thead><tr><th>Mã Voucher</th><th>Hội viên</th><th className="right">Tổng điểm</th><th className="right">Còn lại</th><th className="right">Giới hạn/lần</th><th>Lượt còn</th><th>Hết hạn</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {pagedVouchers.map(v => (
              <tr key={`${v.memberNo}_${v.voucherNo}`} className="clickable" onClick={() => setPrintVc(v)}>
                <td><button type="button" className="code-link" onClick={e => { e.stopPropagation(); setPrintVc(v) }}>{v.voucherNo}</button></td>
                <td><span className="mono">{v.memberNo}</span> · {v.memberName}</td>
                <td className="right tnum">{fmtNum(v.pointVCTotal)}</td>
                <td className="right tnum" style={{ fontWeight: 700, color: 'var(--ok)' }}>{fmtNum(v.pointVCRemain)}</td>
                <td className="right tnum">{fmtNum(v.pointVCLimit)}</td>
                <td className="tnum">{v.qtyUseVCRemain}/{v.qtyUseVCLimit}</td>
                <td className="mono">{fmtDate(v.pointExpireDate)}</td>
                <td><StatusBadge value={v.flagActive} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <button type="button" className="btn ghost xs" onClick={() => setPrintVc(v)}>
                    <Icon name="printer" size={13} /> In E-Voucher
                  </button>
                </td>
              </tr>
            ))}
            {vouchers.length === 0 && <tr><td colSpan={9} className="center muted">Chưa có voucher.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={vouchers.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />

      <div className="section-h"><span>Sổ cái Giao dịch Voucher ({txs.length})</span></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Số giao dịch</th><th>Hội viên</th><th>Loại GD</th><th className="right">Biến động</th><th className="right">Còn lại</th><th>Ngày giao dịch</th></tr></thead>
          <tbody>
            {txs.slice(0, 30).map((t, i) => (
              <tr key={t.autoId || i}>
                <td className="mono">{t.refNo}</td><td className="mono">{t.memberNo}</td>
                <td><StatusBadge value={t.dealPointType} /></td>
                <td className="right tnum">{fmtNum(t.pointChTotal)}</td><td className="right tnum">{fmtNum(t.pointVCRemain)}</td>
                <td className="muted mono">{fmtDateTime(t.createDTimeUTC)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {showIssue && <IssueVoucherModal onClose={() => setShowIssue(false)} onSaved={() => { setShowIssue(false); flash(true, 'Đã phát hành voucher!'); load(q) }} />}
      {showBatchIssue && <BatchIssueVoucherModal onClose={() => setShowBatchIssue(false)} onSaved={(cnt) => { setShowBatchIssue(false); flash(true, `Đã phát hành lô ${cnt} E-Voucher thành công!`); load(q) }} />}
      {printVc && (
        <DetailDrawer
          title={`Phiếu E-Voucher VinaCore — ${printVc.voucherNo}`}
          subtitle={printVc.memberName || printVc.memberNo}
          narrow
          onClose={() => setPrintVc(null)}
          headerExtra={
            <button type="button" className="btn sm" onClick={() => window.print()}>
              <Icon name="printer" size={14} /> In Phiếu Voucher
            </button>
          }
        >
          <div className="print-card-preview">
            <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: 1.2, color: '#fde68a', fontWeight: 700 }}>VinaCore Membership E-Voucher</div>
            <div style={{ fontSize: 22, fontWeight: 800, marginTop: 4 }} className="mono">{printVc.voucherNo}</div>
            <div style={{ marginTop: 8, fontSize: 14 }}>Chủ sở hữu: <b>{printVc.memberName || printVc.memberNo}</b> (<span className="mono">{printVc.memberNo}</span>)</div>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 14, paddingTop: 10, borderTop: '1px solid rgba(255,255,255,0.2)' }}>
              <div><div style={{ fontSize: 11, color: '#fde68a' }}>Giá trị còn lại</div><div style={{ fontSize: 18, fontWeight: 800 }}>{fmtNum(printVc.pointVCRemain)} điểm</div></div>
              <div><div style={{ fontSize: 11, color: '#fde68a' }}>Hạn mức / lần</div><div style={{ fontSize: 18, fontWeight: 800 }}>{fmtNum(printVc.pointVCLimit)} điểm</div></div>
              <div><div style={{ fontSize: 11, color: '#fde68a' }}>Hết hạn</div><div style={{ fontSize: 15, fontWeight: 700 }} className="mono">{fmtDate(printVc.pointExpireDate)}</div></div>
            </div>
          </div>
          <div className="muted">Áp dụng tại toàn bộ xưởng dịch vụ 3S VinaCore trên toàn quốc.</div>
        </DetailDrawer>
      )}
    </>
  )
}

function IssueVoucherModal({ onClose, onSaved }) {
  const [f, setF] = useState({ MemberNo: 'HV000007', VoucherNo: '', PointVCTotal: 1000, PointVCLimit: 500, QtyUseVCLimit: 3, DLCode: 'DL001' })
  const [err, setErr] = useState('')
  const submit = async (e) => {
    e.preventDefault(); setErr('')
    try {
      await api.memberVoucherIssue({
        ...f,
        PointVCTotal: Number(f.PointVCTotal), PointActualVCTotal: Number(f.PointVCTotal),
        PointVCLimit: Number(f.PointVCLimit), QtyUseVCLimit: Number(f.QtyUseVCLimit)
      })
      onSaved()
    } catch (ex) { setErr(ex.message) }
  }
  return (
    <Modal title="Phát hành Voucher cho Hội viên" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="iv-form" className="btn">Phát hành</button></>}>
      <form id="iv-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <PickerField label="Hội viên" type="activeMember" required value={f.MemberNo} onChange={v => setF({ ...f, MemberNo: v })} />
          <div><label>Mã Voucher (trống = tự sinh)</label><input value={f.VoucherNo} onChange={e => setF({ ...f, VoucherNo: e.target.value })} /></div>
          <div><label>Tổng điểm *</label><input type="number" value={f.PointVCTotal} onChange={e => setF({ ...f, PointVCTotal: e.target.value })} required /></div>
          <div><label>Giới hạn/lần</label><input type="number" value={f.PointVCLimit} onChange={e => setF({ ...f, PointVCLimit: e.target.value })} /></div>
          <div><label>Số lượt sử dụng</label><input type="number" value={f.QtyUseVCLimit} onChange={e => setF({ ...f, QtyUseVCLimit: e.target.value })} /></div>
          <PickerField label="Đại lý" type="dealer" value={f.DLCode} onChange={v => setF({ ...f, DLCode: v })} />
        </div>
      </form>
    </Modal>
  )
}

function BatchIssueVoucherModal({ onClose, onSaved }) {
  const [f, setF] = useState({ CardTypeUse: 'G', DLCodeRegis: '', PrmVoucherCode: 'PRM-VIP-2026', PointVCTotal: 500, PointVCLimit: 500, QtyUseVCLimit: 1, PointExpireDate: '' })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.batchIssueVouchers({
        CardTypeUse: f.CardTypeUse || undefined,
        DLCodeRegis: f.DLCodeRegis || undefined,
        PrmVoucherCode: f.PrmVoucherCode,
        PointVCTotal: Number(f.PointVCTotal),
        PointVCLimit: Number(f.PointVCLimit),
        QtyUseVCLimit: Number(f.QtyUseVCLimit),
        PointExpireDate: f.PointExpireDate || undefined
      })
      onSaved(r.issuedCount || 0)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }
  return (
    <Modal title="Phát hành Lô E-Voucher theo Hạng / Đại lý" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="biv-form" className="btn" disabled={saving}>{saving ? 'Đang phát hành...' : 'Phát hành hàng loạt'}</button></>}>
      <form id="biv-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div>
            <label>Hạng thẻ nhận Voucher</label>
            <select value={f.CardTypeUse} onChange={e => setF({ ...f, CardTypeUse: e.target.value })}>
              <option value="">Tất cả hạng</option>
              <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
            </select>
          </div>
          <PickerField label="Đại lý ĐK (trống = toàn quốc)" type="dealer" value={f.DLCodeRegis} onChange={v => setF({ ...f, DLCodeRegis: v })} />
          <div><label>Mã chiến dịch</label><input value={f.PrmVoucherCode} onChange={e => setF({ ...f, PrmVoucherCode: e.target.value })} /></div>
          <div><label>Điểm mỗi Voucher *</label><input type="number" value={f.PointVCTotal} onChange={e => setF({ ...f, PointVCTotal: e.target.value })} required /></div>
          <div><label>Giới hạn/lần</label><input type="number" value={f.PointVCLimit} onChange={e => setF({ ...f, PointVCLimit: e.target.value })} /></div>
          <div><label>Hạn sử dụng</label><input type="date" value={f.PointExpireDate} onChange={e => setF({ ...f, PointExpireDate: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}

/* ============================================================================
   TAB 5: Ghi nhận sử dụng ưu đãi — Lookup theo SĐT hoặc Mã HV + Grid SL nhận lần này
   ============================================================================ */
function DealUsePromotionTab({ flash }) {
  const [deals, setDeals] = useState([])
  const [phoneNo, setPhoneNo] = useState('')
  const [memberNo, setMemberNo] = useState('HV000007')
  const [dlCode, setDlCode] = useState('DL001')
  const [dealNo, setDealNo] = useState(() => `DUP-${Date.now().toString().slice(-6)}`)
  const [cardInfo, setCardInfo] = useState(null)
  const [eligible, setEligible] = useState([])
  const [saving, setSaving] = useState(false)

  const loadDeals = async () => {
    try {
      const r = await api.dealUsePromoDeals({})
      setDeals(r.data?.lst_Crd_DealUsePromotion || r.data?.dataList || r.lst_Crd_DealUsePromotion || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { loadDeals() }, [])

  useVinaPageExport({
    label: 'Ghi nhận Sử dụng Ưu đãi',
    onExcel: () => api.exportTableXlsx({
      title: 'LỊCH SỬ PHIẾU SỬ DỤNG ƯU ĐÃI HỘI VIÊN',
      sheetName: 'SuDungUuDai',
      fileName: 'su-dung-uu-dai-hoi-vien.xlsx',
      columns: [
        { header: 'Số phiếu', key: 'dealUsePrmNo', width: 18 },
        { header: 'Mã kỳ thẻ', key: 'cardNo', width: 16 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Tên hội viên', key: 'memberName', width: 24 },
        { header: 'Đại lý', key: 'dlcpCode', width: 12 },
        { header: 'Thời gian', key: 'usePrmDTime', width: 20 }
      ],
      rows: deals
    }),
    onPdf: () => api.exportTablePdf({
      title: 'LỊCH SỬ PHIẾU SỬ DỤNG ƯU ĐÃI HỘI VIÊN',
      subtitle: `${deals.length} lượt ghi nhận ưu đãi`,
      fileName: 'su-dung-uu-dai-hoi-vien.pdf',
      columns: [
        { header: 'Số phiếu', key: 'dealUsePrmNo', width: 18 },
        { header: 'Mã kỳ thẻ', key: 'cardNo', width: 16 },
        { header: 'Hội viên', key: 'memberName', width: 26 },
        { header: 'Đại lý', key: 'dlcpCode', width: 12 },
        { header: 'Thời gian', key: 'usePrmDTime', width: 18 }
      ],
      rows: deals
    })
  }, [deals])

  const lookupByPhone = async () => {
    if (!phoneNo.trim()) return flash(false, 'Vui lòng nhập Số điện thoại để tra cứu.')
    try {
      const r = await api.dealUsePromoByPhone(phoneNo.trim())
      const d = r.data || {}
      const c = d.crd_Card || null
      const list = d.lst_Crd_DealUsePromotionDtl || []
      setCardInfo(c)
      if (c?.memberNo) setMemberNo(c.memberNo)
      setEligible(list.map(x => ({ ...x, qtyUse: 0 })))
      if (list.length === 0) flash(false, 'Hội viên không có ưu đãi khả dụng trong kỳ hiện tại.')
    } catch (e) { setCardInfo(null); setEligible([]); flash(false, e.message) }
  }

  const lookupByMember = async () => {
    if (!memberNo.trim()) return flash(false, 'Vui lòng nhập hoặc chọn Mã hội viên.')
    try {
      const r = await api.dealUsePromoByMember(memberNo.trim())
      const d = r.data || {}
      const c = d.crd_Card || null
      const list = d.lst_Crd_DealUsePromotionDtl || []
      setCardInfo(c)
      if (c?.phoneNo) setPhoneNo(c.phoneNo)
      setEligible(list.map(x => ({ ...x, qtyUse: 0 })))
      if (list.length === 0) flash(false, 'Hội viên không có ưu đãi khả dụng trong kỳ hiện tại.')
    } catch (e) { setCardInfo(null); setEligible([]); flash(false, e.message) }
  }

  const saveUse = async () => {
    const items = eligible
      .filter(x => Number(x.qtyUse) > 0)
      .map(x => ({ PrProgramCode: x.prProgramCode, QtyPrChTotal: Number(x.qtyUse), Remark: 'Ghi nhận sử dụng ưu đãi tại xưởng' }))
    if (items.length === 0) return flash(false, 'Nhập SL nhận lần này > 0 cho ít nhất 1 ưu đãi.')
    setSaving(true)
    try {
      await api.dealUsePromoSave({ CardNo: cardInfo?.cardNo, DLCPCode: dlCode, Lst_Crd_DealUsePromotionDtl: items })
      flash(true, 'Đã ghi nhận sử dụng ưu đãi thành công!')
      setDealNo(`DUP-${Date.now().toString().slice(-6)}`)
      setEligible([]); setCardInfo(null); loadDeals()
    } catch (e) { flash(false, e.message) }
    finally { setSaving(false) }
  }

  return (
    <div>
      <div className="cfb-card">
        <div className="cfb-head">
          <div className="cfb-title"><Icon name="gift" size={14} /><span>Tra cứu hội viên ghi nhận sử dụng ưu đãi</span></div>
          <button type="button" className="btn sm" disabled={eligible.length === 0 || saving} onClick={saveUse}>
            {saving ? 'Đang lưu...' : 'Lưu ghi nhận ưu đãi'}
          </button>
        </div>
        <div className="cfb-body">
          <div className="cfb-grid">
            <div><label>Mã lần ghi nhận</label><input value={dealNo} readOnly /></div>
            <div>
              <label>Số điện thoại *</label>
              <div className="picker-box">
                <input id="dup-phone-input" value={phoneNo} onChange={e => setPhoneNo(e.target.value)} onKeyDown={e => e.key === 'Enter' && lookupByPhone()} placeholder="0901..." />
                <button type="button" id="btn-dup-phone-lookup" className="btn sm" onClick={lookupByPhone} title="Tra cứu theo Số điện thoại"><Icon name="search" size={14} /></button>
              </div>
            </div>
            <div>
              <label>Mã hội viên *</label>
              <div className="picker-box">
                <input id="dup-member-input" value={memberNo} onChange={e => setMemberNo(e.target.value)} onKeyDown={e => e.key === 'Enter' && lookupByMember()} placeholder="HV000007" />
                <button type="button" id="btn-dup-member-lookup" className="btn sm" onClick={lookupByMember} title="Tra cứu theo Mã hội viên"><Icon name="search" size={14} /></button>
              </div>
            </div>
            <PickerField label="Đại lý ghi nhận" type="dealer" value={dlCode} onChange={setDlCode} />
            <div><label>Tên khách hàng</label><input id="dup-membername-input" value={cardInfo?.memberName || ''} readOnly placeholder="Tự điền khi tra cứu" /></div>
            <div><label>Mã kỳ xét hạng</label><input id="dup-cardno-input" value={cardInfo?.cardNo || ''} readOnly /></div>
            <div><label>Biển số xe</label><input id="dup-carno-input" value={cardInfo?.carNo || ''} readOnly /></div>
            <div><label>Số khung (VIN)</label><input id="dup-vin-input" value={cardInfo?.vin || ''} readOnly /></div>
            <div><label>Hạng sử dụng</label><input id="dup-rank-input" value={cardInfo?.cardTypeUse || ''} readOnly /></div>
          </div>
        </div>
      </div>

      {eligible.length > 0 && (
        <div className="card" style={{ background: 'var(--brand-soft)', borderColor: 'var(--brand-border)' }}>
          <div className="section-h" style={{ marginTop: 0 }}>
            <span>Thông tin ưu đãi khả dụng — Thẻ <span className="mono">{cardInfo?.cardNo}</span> (<RankBadge rank={cardInfo?.cardTypeUse} />)</span>
            <button type="button" className="btn sm" disabled={saving} onClick={saveUse}>Lưu xác nhận sử dụng</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>STT</th><th>Mã chương trình</th><th>Tên chương trình</th><th>Hiệu lực</th><th className="right">SL ưu đãi</th><th className="right">SL còn lại</th><th style={{ width: 150 }}>SL nhận lần này</th></tr></thead>
              <tbody>
                {eligible.map((x, i) => (
                  <tr key={x.prProgramCode}>
                    <td>{i + 1}</td>
                    <td className="mono"><b>{x.prProgramCode}</b></td>
                    <td><b>{x.prProgramName}</b><div className="muted" style={{ fontSize: 11.5 }}>{x.remark || ''}</div></td>
                    <td className="mono" style={{ fontSize: 12 }}>{fmtDate(x.effDateStart)} → {fmtDate(x.effDateEnd)}</td>
                    <td className="right tnum">{fmtNum(x.qtyPr)} {x.unit}</td>
                    <td className="right tnum" style={{ fontWeight: 700, color: 'var(--ok)' }}>{fmtNum(x.qtyRemain)} {x.unit}</td>
                    <td><input type="number" min="0" max={x.qtyRemain} value={x.qtyUse} onChange={e => setEligible(p => p.map((r, idx) => idx === i ? { ...r, qtyUse: e.target.value } : r))} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      <div className="section-h"><span>Lịch sử Phiếu sử dụng ưu đãi ({deals.length})</span></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Số phiếu</th><th>Mã kỳ thẻ</th><th>Hội viên</th><th>Đại lý</th><th>Thời gian</th></tr></thead>
          <tbody>
            {deals.map((d, i) => (
              <tr key={d.dealUsePrmNo || i}><td className="mono"><b>{d.dealUsePrmNo}</b></td><td className="mono">{d.cardNo}</td><td>{d.memberNo} · {d.memberName}</td><td className="mono">{d.dlcpCode}</td><td className="muted mono">{fmtDateTime(d.usePrmDTime)}</td></tr>
            ))}
            {deals.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có phiếu sử dụng ưu đãi.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  )
}
