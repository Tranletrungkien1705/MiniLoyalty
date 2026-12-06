/**
 * PromotionsVouchersPage.jsx — Quản lý Chương trình Ưu đãi, Voucher Xe mới,
 * Voucher Hội viên (kèm In E-Voucher) và Sử dụng Ưu đãi.
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsv, exportRowsToCsv, fmtNum, todayIso } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash, Modal, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'

export default function PromotionsVouchersPage() {
  const [tab, setTab] = useState('promo')
  const [msg, setMsg] = useState(null)
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Chương trình Ưu đãi &amp; Voucher <span className="pill">port 1:1 Mst_PromotionProgram, Prm_VoucherNewCar, Crd_MemberVoucher</span></h1>
            <div className="muted">Cấu hình CT Ưu đãi đa dòng theo hạng thẻ · Voucher Xe mới · Phát hành &amp; Sử dụng Voucher hội viên</div>
          </div>
          <div className="row">
            {tab === 'voucherNew' && <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/prm-voucher-new-car/export', {})}>Xuất CSV Voucher XM</button>}
            {tab === 'memberVc' && <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/crd-member-voucher-tx/export-rpt', {})}>Xuất CSV GD Voucher</button>}
          </div>
        </div>

        <div className="tabs">
          <button type="button" id="tab-promo" className={`tab-btn ${tab === 'promo' ? 'active' : ''}`} onClick={() => setTab('promo')}>CT Ưu đãi (Mst_PromotionProgram)</button>
          <button type="button" id="tab-vnew" className={`tab-btn ${tab === 'voucherNew' ? 'active' : ''}`} onClick={() => setTab('voucherNew')}>Voucher Xe mới (Prm_VoucherNewCar)</button>
          <button type="button" id="tab-mvc" className={`tab-btn ${tab === 'memberVc' ? 'active' : ''}`} onClick={() => setTab('memberVc')}>Voucher Hội viên (Crd_MemberVoucher)</button>
          <button type="button" id="tab-usep" className={`tab-btn ${tab === 'usePromo' ? 'active' : ''}`} onClick={() => setTab('usePromo')}>Sử dụng Ưu đãi (Crd_DealUsePromotion)</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'promo' && <PromoProgramsTab flash={flash} />}
        {tab === 'voucherNew' && <VoucherNewCarTab flash={flash} />}
        {tab === 'memberVc' && <MemberVoucherTab flash={flash} />}
        {tab === 'usePromo' && <DealUsePromotionTab flash={flash} />}
      </div>
    </div>
  )
}

function PromoProgramsTab({ flash }) {
  const [rows, setRows] = useState([])
  const [dtls, setDtls] = useState([])
  const [specs, setSpecs] = useState([])
  const [kw, setKw] = useState('')
  const [showCreate, setShowCreate] = useState(false)
  const [selected, setSelected] = useState(null)

  const load = async (q = kw) => {
    try {
      const r = await api.promoGet({ KeyWord: q })
      setRows(r.lst_Mst_PromotionProgram || [])
      setDtls(r.lst_Mst_PromotionProgramDtl || [])
      setSpecs(r.lst_Mst_PromotionProgramSpec || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load('') }, [])

  const del = async (code) => {
    try {
      await api.promoDelete({ PrProgramCode: code })
      flash(true, `Đã xóa chương trình ${code}!`)
      load(kw)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <div className="filter-bar">
        <div className="f-item" style={{ minWidth: 240 }}><label>Tìm kiếm mã / tên CT</label><input value={kw} onChange={e => setKw(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(kw)} placeholder="PRM-..." /></div>
        <button type="button" className="btn sm" onClick={() => load(kw)}>Tra cứu</button>
        <div className="sp" />
        <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('Mst_PromotionProgram.csv', rows)}>Xuất CSV</button>
        <button type="button" id="btn-new-promo" className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Chương trình Ưu đãi</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã CT</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Phạm vi ĐL</th><th>Chi tiết hạng</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {rows.map(p => {
              const pDtls = dtls.filter(d => d.prProgramCode === p.prProgramCode)
              const pSpecs = specs.filter(s => s.prProgramCode === p.prProgramCode)
              return (
                <tr key={p.prProgramCode} className="clickable" onClick={() => setSelected({ p, pDtls, pSpecs })}>
                  <td className="mono"><b>{p.prProgramCode}</b></td>
                  <td><b>{p.prProgramName}</b><div className="muted" style={{ fontSize: 11.5 }}>{p.remark || ''}</div></td>
                  <td className="mono" style={{ fontSize: 12 }}>{p.effDateStart} → {p.effDateEnd}</td>
                  <td>{p.flagAllDL === '1' ? <span className="pill">Tất cả ĐL</span> : `${pSpecs.length} ĐL`}</td>
                  <td style={{ fontSize: 12 }}>{pDtls.map(d => `${d.cardType}:${d.qty}${d.unit}`).join(' · ') || '—'}</td>
                  <td><StatusBadge value={p.flagActive} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <button type="button" className="btn danger xs" onClick={() => del(p.prProgramCode)}>Xóa</button>
                  </td>
                </tr>
              )
            })}
            {rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Chưa có chương trình ưu đãi.</td></tr>}
          </tbody>
        </table>
      </div>

      {showCreate && (
        <PromoCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(code) => { setShowCreate(false); flash(true, `Đã lưu chương trình ${code}!`); load(kw) }}
        />
      )}

      {selected && (
        <Modal title={`Chi tiết CT Ưu đãi ${selected.p.prProgramCode}`} size="wide" onClose={() => setSelected(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Mã CT</span><span className="v mono">{selected.p.prProgramCode}</span></div>
            <div className="dl-item"><span className="k">Tên chương trình</span><span className="v">{selected.p.prProgramName}</span></div>
            <div className="dl-item"><span className="k">Hiệu lực</span><span className="v">{selected.p.effDateStart} → {selected.p.effDateEnd}</span></div>
            <div className="dl-item"><span className="k">Ghi chú</span><span className="v">{selected.p.remark || '—'}</span></div>
          </div>
          <div className="section-h">Định mức theo Hạng thẻ ({selected.pDtls.length})</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Hạng thẻ</th><th className="right">Số lượng</th><th>ĐVT</th><th>Trạng thái</th></tr></thead>
              <tbody>{selected.pDtls.map((d, i) => <tr key={i}><td><RankBadge rank={d.cardType} /></td><td className="right">{d.qty}</td><td>{d.unit}</td><td><StatusBadge value={d.flagActive} /></td></tr>)}</tbody>
            </table>
          </div>
          {selected.p.flagAllDL !== '1' && (
            <>
              <div className="section-h">Đại lý áp dụng ({selected.pSpecs.length})</div>
              <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>{selected.pSpecs.map((s, i) => <span key={i} className="pill">{s.dlCode}</span>)}</div>
            </>
          )}
        </Modal>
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
      title="Tạo Chương trình Ưu đãi đa dòng (Mst_PromotionProgram)"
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
              <option value="1">Áp dụng tất cả đại lý (1)</option>
              <option value="0">Chỉ đại lý chỉ định (0)</option>
            </select>
          </div>
          <div><label>Ghi chú</label><input value={hdr.Remark} onChange={e => setHdr({ ...hdr, Remark: e.target.value })} /></div>
        </div>

        <div className="section-h">
          <span>Định mức theo Hạng thẻ (Lst_Mst_PromotionProgramDtl)</span>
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
                      <option value="I">I</option><option value="N">N</option><option value="S">S</option><option value="G">G</option><option value="P">P</option>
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
              <button type="button" className="btn ghost xs" onClick={() => setShowPickDl(true)}>+ Chọn Đại lý (Popup)</button>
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

function VoucherNewCarTab({ flash }) {
  const [rows, setRows] = useState([])
  const [showCreate, setShowCreate] = useState(false)

  const load = async () => {
    try {
      const r = await api.prmVoucherNewCarGet({ Ft_PageIndex: 0, Ft_PageSize: 50 })
      setRows(r.lst_Prm_VoucherNewCar || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load() }, [])

  const act = async (code, type) => {
    try {
      if (type === 'approve') await api.prmVoucherNewCarApprove({ PrmVoucherCode: code })
      else if (type === 'finish') await api.prmVoucherNewCarFinish({ PrmVoucherCode: code })
      else await api.prmVoucherNewCarCancel({ PrmVoucherCode: code })
      flash(true, `Đã ${type} CT Voucher ${code}!`)
      load()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <div className="toolbar">
        <span className="muted">Quản lý chương trình Voucher tặng khi mua xe mới (Prm_VoucherNewCar)</span>
        <div className="sp" />
        <button type="button" className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo CT Voucher Xe mới</button>
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã CT</th><th>Tên chương trình</th><th>Hiệu lực</th><th>Điểm AllModel</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
          <tbody>
            {rows.map(r => (
              <tr key={r.prmVoucherCode}>
                <td className="mono"><b>{r.prmVoucherCode}</b></td>
                <td>{r.prmVoucherName}</td>
                <td className="mono" style={{ fontSize: 12 }}>{r.effDateStart} → {r.effDateEnd || '∞'}</td>
                <td className="right">{r.flagAllModel === '1' ? fmtNum(r.pointVoucherAllModel) : 'Theo dòng xe'}</td>
                <td><StatusBadge value={r.prmVoucherStatus} /></td>
                <td>
                  <div className="row" style={{ gap: 4 }}>
                    {r.prmVoucherStatus === 'PENDING' && <button type="button" className="btn info xs" onClick={() => act(r.prmVoucherCode, 'approve')}>Duyệt</button>}
                    {r.prmVoucherStatus === 'APPROVE' && <button type="button" className="btn success xs" onClick={() => act(r.prmVoucherCode, 'finish')}>Hoàn tất</button>}
                    {(r.prmVoucherStatus === 'PENDING' || r.prmVoucherStatus === 'APPROVE') && <button type="button" className="btn gray xs" onClick={() => act(r.prmVoucherCode, 'cancel')}>Hủy</button>}
                  </div>
                </td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={6} className="center muted" style={{ padding: 20 }}>Chưa có CT Voucher.</td></tr>}
          </tbody>
        </table>
      </div>
      {showCreate && <VoucherNewCarCreateModal onClose={() => setShowCreate(false)} onSaved={() => { setShowCreate(false); flash(true, 'Đã tạo CT Voucher xe mới!'); load() }} />}
    </>
  )
}

function VoucherNewCarCreateModal({ onClose, onSaved }) {
  const [hdr, setHdr] = useState({
    PrmVoucherCode: `PRM-VNC-${Date.now().toString().slice(-5)}`,
    PrmVoucherName: '', EffDateStart: todayIso(), EffDateEnd: '2027-12-31',
    FlagAllModel: '1', PointVoucherAllModel: 1000, PointUseLimitAllModel: 500, ValidityPeriod: 12, QtyDayLimitFDlvDate: 30
  })
  const [err, setErr] = useState('')
  const submit = async (e) => {
    e.preventDefault(); setErr('')
    try {
      await api.prmVoucherNewCarSave({
        Prm_VoucherNewCar: {
          ...hdr,
          PointVoucherAllModel: Number(hdr.PointVoucherAllModel) || 0,
          PointUseLimitAllModel: Number(hdr.PointUseLimitAllModel) || 0,
        },
        Lst_Prm_VoucherNewCarDtl: [],
        Lst_Prm_VoucherNewCarSpec: []
      })
      onSaved()
    } catch (ex) { setErr(ex.message) }
  }
  return (
    <Modal title="Tạo CT Voucher Xe mới (Prm_VoucherNewCar)" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="vnc-form" className="btn">Lưu CT Voucher</button></>}>
      <form id="vnc-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Mã CT *</label><input value={hdr.PrmVoucherCode} onChange={e => setHdr({ ...hdr, PrmVoucherCode: e.target.value })} required /></div>
          <div><label>Tên CT *</label><input value={hdr.PrmVoucherName} onChange={e => setHdr({ ...hdr, PrmVoucherName: e.target.value })} required /></div>
          <div><label>Hiệu lực từ *</label><input type="date" value={hdr.EffDateStart} onChange={e => setHdr({ ...hdr, EffDateStart: e.target.value })} required /></div>
          <div><label>Hiệu lực đến *</label><input type="date" value={hdr.EffDateEnd} onChange={e => setHdr({ ...hdr, EffDateEnd: e.target.value })} required /></div>
          <div><label>Điểm tặng (AllModel)</label><input type="number" value={hdr.PointVoucherAllModel} onChange={e => setHdr({ ...hdr, PointVoucherAllModel: e.target.value })} /></div>
          <div><label>Giới hạn dùng/lần</label><input type="number" value={hdr.PointUseLimitAllModel} onChange={e => setHdr({ ...hdr, PointUseLimitAllModel: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}

function MemberVoucherTab({ flash }) {
  const [vouchers, setVouchers] = useState([])
  const [txs, setTxs] = useState([])
  const [showIssue, setShowIssue] = useState(false)
  const [printVc, setPrintVc] = useState(null)

  const load = async () => {
    try {
      const [v, t] = await Promise.all([api.memberVoucherList({}), api.memberVoucherTxSearch({})])
      setVouchers(v.items || []); setTxs(t.items || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load() }, [])

  return (
    <>
      <div className="toolbar">
        <span className="muted">Voucher hiện có của hội viên: <b>{vouchers.length}</b></span>
        <div className="sp" />
        <button type="button" className="btn sm" onClick={() => setShowIssue(true)}>+ Phát hành Voucher (VOUCHERXM)</button>
      </div>
      <div className="table-wrap" style={{ marginBottom: 16 }}>
        <table>
          <thead><tr><th>Mã Voucher</th><th>Hội viên</th><th className="right">Tổng điểm</th><th className="right">Còn lại</th><th className="right">Giới hạn/lần</th><th>Lượt còn</th><th>Hết hạn</th><th>TT</th><th>Thao tác</th></tr></thead>
          <tbody>
            {vouchers.map(v => (
              <tr key={`${v.memberNo}_${v.voucherNo}`}>
                <td className="mono"><b>{v.voucherNo}</b></td>
                <td><span className="mono">{v.memberNo}</span> · {v.memberName}</td>
                <td className="right">{fmtNum(v.pointVCTotal)}</td>
                <td className="right" style={{ fontWeight: 700, color: 'var(--success)' }}>{fmtNum(v.pointVCRemain)}</td>
                <td className="right">{fmtNum(v.pointVCLimit)}</td>
                <td>{v.qtyUseVCRemain}/{v.qtyUseVCLimit}</td>
                <td className="mono">{v.pointExpireDate}</td>
                <td><StatusBadge value={v.flagActive} /></td>
                <td>
                  <button type="button" className="btn ghost xs" onClick={() => setPrintVc(v)}>
                    <Icon name="printer" size={13} /> In Voucher
                  </button>
                </td>
              </tr>
            ))}
            {vouchers.length === 0 && <tr><td colSpan={9} className="center muted">Chưa có voucher.</td></tr>}
          </tbody>
        </table>
      </div>

      <div className="section-h"><span>Sổ cái Giao dịch Voucher ({txs.length})</span></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>RefNo</th><th>Hội viên</th><th>Loại GD</th><th className="right">Biến động</th><th className="right">Còn lại</th><th>Ngày GD</th></tr></thead>
          <tbody>
            {txs.slice(0, 30).map((t, i) => (
              <tr key={t.autoId || i}>
                <td className="mono">{t.refNo}</td><td className="mono">{t.memberNo}</td>
                <td><StatusBadge value={t.dealPointType} /></td>
                <td className="right">{fmtNum(t.pointChTotal)}</td><td className="right">{fmtNum(t.pointVCRemain)}</td>
                <td className="muted">{t.createDTimeUTC}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {showIssue && <IssueVoucherModal onClose={() => setShowIssue(false)} onSaved={() => { setShowIssue(false); flash(true, 'Đã phát hành voucher!'); load() }} />}
      {printVc && (
        <Modal
          title={`Phiếu E-Voucher Hyundai — ${printVc.voucherNo}`}
          onClose={() => setPrintVc(null)}
          footer={
            <>
              <button type="button" className="btn no-print" onClick={() => window.print()}>
                <Icon name="printer" size={15} /> In Phiếu Voucher
              </button>
              <button type="button" className="btn gray no-print" onClick={() => setPrintVc(null)}>Đóng</button>
            </>
          }
        >
          <div className="print-card-preview">
            <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: 1.2, color: '#fde68a', fontWeight: 700 }}>Hyundai Membership E-Voucher</div>
            <div style={{ fontSize: 22, fontWeight: 800, marginTop: 4 }} className="mono">{printVc.voucherNo}</div>
            <div style={{ marginTop: 8, fontSize: 14 }}>Chủ sở hữu: <b>{printVc.memberName || printVc.memberNo}</b> (<span className="mono">{printVc.memberNo}</span>)</div>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 14, paddingTop: 10, borderTop: '1px solid rgba(255,255,255,0.2)' }}>
              <div><div style={{ fontSize: 11, color: '#fde68a' }}>Giá trị còn lại</div><div style={{ fontSize: 18, fontWeight: 800 }}>{fmtNum(printVc.pointVCRemain)} điểm</div></div>
              <div><div style={{ fontSize: 11, color: '#fde68a' }}>Hạn mức / lần</div><div style={{ fontSize: 18, fontWeight: 800 }}>{fmtNum(printVc.pointVCLimit)} điểm</div></div>
              <div><div style={{ fontSize: 11, color: '#fde68a' }}>Hết hạn</div><div style={{ fontSize: 15, fontWeight: 700 }} className="mono">{printVc.pointExpireDate}</div></div>
            </div>
          </div>
          <div className="muted">Áp dụng tại toàn bộ xưởng dịch vụ 3S Hyundai Thành Công trên toàn quốc.</div>
        </Modal>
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
    <Modal title="Phát hành Voucher cho Hội viên (VOUCHERXM)" onClose={onClose} footer={<><button type="button" className="btn gray" onClick={onClose}>Hủy</button><button type="submit" form="iv-form" className="btn">Phát hành</button></>}>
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

function DealUsePromotionTab({ flash }) {
  const [deals, setDeals] = useState([])
  const [memberNo, setMemberNo] = useState('HV000007')
  const [eligible, setEligible] = useState([])
  const [cardNo, setCardNo] = useState('')
  const [dlCode, setDlCode] = useState('DL001')

  const loadDeals = async () => {
    try {
      const r = await api.dealUsePromoDeals({})
      setDeals(r.data?.lst_Crd_DealUsePromotion || r.lst_Crd_DealUsePromotion || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { loadDeals() }, [])

  const checkEligible = async () => {
    try {
      const r = await api.dealUsePromoForMember({ MemberNo: memberNo })
      const list = r.data?.lst_Mst_PromotionProgram || r.lst_Mst_PromotionProgram || []
      setEligible(list.map(x => ({ ...x, qtyUse: 1 })))
      if (list.length > 0) setCardNo(list[0].cardNo || '')
      else flash(false, 'Hội viên không có ưu đãi khả dụng.')
    } catch (e) { flash(false, e.message) }
  }

  const saveUse = async () => {
    const items = eligible.filter(x => Number(x.qtyUse) > 0).map(x => ({ PrProgramCode: x.prProgramCode, QtyPrChTotal: Number(x.qtyUse), Remark: 'Dùng ưu đãi qua SPA' }))
    if (items.length === 0) return
    try {
      await api.dealUsePromoSave({ CardNo: cardNo, DLCPCode: dlCode, Lst_Crd_DealUsePromotionDtl: items })
      flash(true, 'Đã ghi nhận sử dụng ưu đãi thành công!')
      setEligible([]); loadDeals()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="filter-bar">
        <div className="f-item" style={{ minWidth: 210 }}>
          <PickerField label="Kiểm tra ưu đãi cho Hội viên" type="activeMember" value={memberNo} onChange={setMemberNo} />
        </div>
        <div className="f-item" style={{ minWidth: 180 }}>
          <PickerField label="Đại lý thực hiện" type="dealer" value={dlCode} onChange={setDlCode} />
        </div>
        <button type="button" className="btn sm" onClick={checkEligible}>Kiểm tra ưu đãi khả dụng</button>
      </div>

      {eligible.length > 0 && (
        <div className="card" style={{ background: 'var(--brand-soft)' }}>
          <div className="section-h" style={{ marginTop: 0 }}>
            <span>Ưu đãi đủ điều kiện cho thẻ <span className="mono">{cardNo}</span></span>
            <button type="button" className="btn sm" onClick={saveUse}>Xác nhận Sử dụng ưu đãi</button>
          </div>
          <table>
            <thead><tr><th>Mã CT</th><th>Tên ưu đãi</th><th>Còn lại</th><th>Số lượng dùng</th></tr></thead>
            <tbody>
              {eligible.map((x, i) => (
                <tr key={x.prProgramCode}>
                  <td className="mono">{x.prProgramCode}</td><td>{x.prProgramName}</td>
                  <td>{x.qtyRemain} {x.unit}</td>
                  <td style={{ width: 140 }}><input type="number" min="0" max={x.qtyRemain} value={x.qtyUse} onChange={e => setEligible(p => p.map((r, idx) => idx === i ? { ...r, qtyUse: e.target.value } : r))} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <div className="section-h"><span>Lịch sử Phiếu sử dụng ưu đãi ({deals.length})</span></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Số phiếu</th><th>Số thẻ</th><th>Hội viên</th><th>Đại lý</th><th>Thời gian</th></tr></thead>
          <tbody>
            {deals.map((d, i) => (
              <tr key={d.dealUsePrmNo || i}><td className="mono">{d.dealUsePrmNo}</td><td className="mono">{d.cardNo}</td><td>{d.memberNo} · {d.memberName}</td><td className="mono">{d.dlcpCode}</td><td className="muted">{d.usePrmDTime}</td></tr>
            ))}
            {deals.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có phiếu sử dụng ưu đãi.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  )
}
