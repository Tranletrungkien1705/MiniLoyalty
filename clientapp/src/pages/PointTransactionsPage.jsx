import React, { useEffect, useState } from 'react'
import { api, downloadCsv, exportRowsToCsv, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { CollapsibleFilterBar, DetailDrawer } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'

export default function PointTransactionsPage() {
  const [tab, setTab] = useState('tx')
  const [msg, setMsg] = useState(null)
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Giao dịch Điểm &amp; Quyết toán Dịch vụ RO</h1>
            <div className="muted">Tích/Tiêu điểm (1 điểm = 1.000₫) · Phiếu dịch vụ RO đa dòng &amp; Voucher · Tính thử và Quyết toán</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyXlsx().catch(e => flash(false, e.message))}>Xuất Excel (.xlsx)</button>
            <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyPdf().catch(e => flash(false, e.message))}>In / Tải PDF</button>
            {tab === 'tx' && <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/crd-card-transaction/export', {})}>Xuất CSV GD</button>}
          </div>
        </div>

        <div className="tabs">
          <button type="button" id="tab-tx" className={`tab-btn ${tab === 'tx' ? 'active' : ''}`} onClick={() => setTab('tx')}>Sổ cái Điểm</button>
          <button type="button" id="tab-ro" className={`tab-btn ${tab === 'ro' ? 'active' : ''}`} onClick={() => setTab('ro')}>Quyết toán RO đa dòng</button>
          <button type="button" id="tab-batch" className={`tab-btn ${tab === 'batch' ? 'active' : ''}`} onClick={() => setTab('batch')}>Tích điểm Mua xe &amp; Sinh nhật</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'tx' && <CardTransactionsTab flash={flash} />}
        {tab === 'ro' && <DealSerRoTab flash={flash} />}
        {tab === 'batch' && <BatchPointTab flash={flash} />}
      </div>
    </div>
  )
}

function CardTransactionsTab({ flash }) {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ CardNo: '', MemberNo: '', DealPointType: '', DLCode: '', Ft_PageIndex: 0, Ft_PageSize: 20 })
  const [loading, setLoading] = useState(false)
  const [showCreate, setShowCreate] = useState(false)
  const [detail, setDetail] = useState(null)

  const load = async (f = filter, promoOnly = false) => {
    setLoading(true)
    try {
      const clean = {}
      for (const [k, v] of Object.entries(f)) if (v !== '' && v !== null) clean[k] = v
      const r = promoOnly ? await api.crdTxSearchPromo(clean) : await api.crdTxSearch(clean)
      setRows(r.items || []); setTotal(r.total || 0)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load(filter) }, [filter.Ft_PageIndex])

  return (
    <>
      <CollapsibleFilterBar
        title="Điều kiện tra cứu sổ cái điểm"
        activeCount={Object.entries(filter).filter(([k, v]) => !k.startsWith('Ft_') && v !== '').length}
        onSearch={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); load(nf, false) }}
        onReset={() => { const nf = { CardNo: '', MemberNo: '', DealPointType: '', DLCode: '', Ft_PageIndex: 0, Ft_PageSize: 20 }; setFilter(nf); load(nf, false) }}
        headerActions={
          <div className="row" style={{ gap: 6 }}>
            <button type="button" className="btn ghost xs" onClick={() => load(filter, true)}>Lọc giao dịch ưu đãi</button>
            <button type="button" id="btn-open-create-tx" className="btn xs" onClick={() => setShowCreate(true)}>+ Phát sinh giao dịch điểm</button>
          </div>
        }
      >
        <PickerField label="Số thẻ" type="card" value={filter.CardNo} onChange={v => setFilter({ ...filter, CardNo: v })} />
        <PickerField label="Hội viên" type="member" value={filter.MemberNo} onChange={v => setFilter({ ...filter, MemberNo: v })} />
        <div>
          <label>Loại giao dịch</label>
          <select value={filter.DealPointType} onChange={e => setFilter({ ...filter, DealPointType: e.target.value })}>
            <option value="">Tất cả</option>
            <option value="POINTINCREASE">Tích điểm dịch vụ</option>
            <option value="POINTUSE">Tiêu điểm</option>
            <option value="SALES">Mua xe</option>
            <option value="PRPROGRAM">Ưu đãi</option>
            <option value="INTRODUCTION">Giới thiệu</option>
          </select>
        </div>
        <PickerField label="Đại lý" type="dealer" value={filter.DLCode} onChange={v => setFilter({ ...filter, DLCode: v })} />
      </CollapsibleFilterBar>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Mã GD (RefNo)</th><th>Số thẻ</th><th>Hội viên</th><th>Hạng</th><th>Loại GD</th>
              <th className="right">Số tiền</th><th className="right">Điểm biến động</th><th>Đại lý</th><th>Thời gian UTC</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có giao dịch.</td></tr>}
            {!loading && rows.map((t, i) => (
              <tr key={(t.refNo || i) + '_' + i} className="clickable" onClick={() => setDetail(t)}>
                <td className="mono"><b>{t.refNo}</b></td>
                <td className="mono">{t.cardNo}</td>
                <td><span className="mono">{t.memberNo}</span> {t.cm_MemberName ? `· ${t.cm_MemberName}` : ''}</td>
                <td><RankBadge rank={t.cardTypeUse} /></td>
                <td><StatusBadge value={t.dealPointType} /></td>
                <td className="right">{fmtMoney(t.amountChTotal)}</td>
                <td className="right" style={{ fontWeight: 700, color: (t.pointChTotal || 0) >= 0 ? 'var(--success)' : 'var(--danger)' }}>
                  {(t.pointChTotal || 0) >= 0 ? '+' : ''}{fmtNum(t.pointChTotal)}
                </td>
                <td className="mono">{t.dlCode}</td>
                <td className="muted" style={{ fontSize: 11.5 }}>{t.createDTimeUTC}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={filter.Ft_PageIndex + 1} pageSize={filter.Ft_PageSize} total={total} onPage={p => setFilter({ ...filter, Ft_PageIndex: p - 1 })} />

      {showCreate && (
        <CreateCardTxModal
          onClose={() => setShowCreate(false)}
          onSaved={(d) => {
            setShowCreate(false)
            flash(true, `Đã ghi nhận GD ${d?.crd_CardTransaction?.refNo || ''} · Số dư mới: ${fmtNum(d?.cardPointAvail)} điểm!`)
            load(filter)
          }}
        />
      )}

      {detail && (
        <DetailDrawer title={`Chi tiết Giao dịch — ${detail.refNo}`} subtitle={detail.cardNo} narrow onClose={() => setDetail(null)}>
          <div className="dl">
            {Object.entries(detail).map(([k, v]) => (
              <div className="dl-item" key={k}><span className="k">{k}</span><span className="v">{v ?? '—'}</span></div>
            ))}
          </div>
        </DetailDrawer>
      )}
    </>
  )
}

function CreateCardTxModal({ onClose, onSaved }) {
  const [f, setF] = useState({
    CardNo: 'HV000007-01', TransactionNo: '', DealPointType: 'POINTINCREASE',
    AmountChTotal: 2000000, PointRef: 0, DLCode: 'DL001', PrProgramCode: '', Remark: 'Tích điểm giao dịch dịch vụ'
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.crdTxCreate({
        ...f,
        AmountChTotal: Number(f.AmountChTotal) || 0,
        PointRef: Number(f.PointRef) || 0,
      })
      onSaved(r.data)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Phát sinh Giao dịch Điểm"
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="ctx-form" id="btn-submit-tx" className="btn" disabled={saving}>
            {saving ? 'Đang ghi nhận...' : 'Ghi nhận giao dịch'}
          </button>
        </>
      }
    >
      <form id="ctx-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <PickerField
            label="Số thẻ (CardNo)"
            type="card"
            required
            value={f.CardNo}
            onChange={v => setF({ ...f, CardNo: v })}
          />
          <div>
            <label>Loại giao dịch (DealPointType) *</label>
            <select id="tx-type" value={f.DealPointType} onChange={e => setF({ ...f, DealPointType: e.target.value })}>
              <option value="POINTINCREASE">POINTINCREASE (Tích điểm DV)</option>
              <option value="POINTUSE">POINTUSE (Tiêu điểm)</option>
              <option value="SALES">SALES (Tích điểm mua xe)</option>
              <option value="PRPROGRAM">PRPROGRAM (Ưu đãi)</option>
            </select>
          </div>
          <div>
            <label>Số tiền (VNĐ — 1.000đ = 1 điểm)</label>
            <input id="tx-amount" type="number" value={f.AmountChTotal} onChange={e => setF({ ...f, AmountChTotal: e.target.value })} />
          </div>
          <div>
            <label>Số điểm (0 = tự quy đổi từ tiền)</label>
            <input id="tx-points" type="number" value={f.PointRef} onChange={e => setF({ ...f, PointRef: e.target.value })} />
          </div>
          <PickerField label="Đại lý thực hiện (DLCode)" type="dealer" value={f.DLCode} onChange={v => setF({ ...f, DLCode: v })} />
          <PickerField label="Mã CT Ưu đãi (nếu có)" type="promotion" value={f.PrProgramCode} onChange={v => setF({ ...f, PrProgramCode: v })} />
          <div><label>Mã tham chiếu (RefNo)</label><input value={f.TransactionNo} onChange={e => setF({ ...f, TransactionNo: e.target.value })} placeholder="Tự sinh nếu trống" /></div>
          <div><label>Diễn giải</label><input id="tx-remark" value={f.Remark} onChange={e => setF({ ...f, Remark: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}

function DealSerRoTab({ flash }) {
  const [rows, setRows] = useState([])
  const [summary, setSummary] = useState(null)
  const [showForm, setShowForm] = useState(false)
  const [detail, setDetail] = useState(null)

  const load = async () => {
    try {
      const r = await api.dealSerRoSearch({})
      setRows(r.data?.lst_Crd_DealSerRO || [])
      setSummary(r.data?.mySummaryTable || null)
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load() }, [])

  const openDetail = async (no) => {
    try {
      const r = await api.dealSerRoDetail(no)
      setDetail(r.data)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="toolbar">
        {summary && (
          <div className="row" style={{ flexWrap: 'wrap', gap: 10 }}>
            <span className="pill">Tổng RO: <b>{summary.totalROCount}</b></span>
            <span className="pill">Tổng tiền RO: <b>{fmtMoney(summary.sumTotalAmountRO)}</b></span>
            <span className="pill">Tổng điểm tích: <b>{fmtNum(summary.sumPointTotal)}</b></span>
            <span className="pill">Tổng chiết khấu: <b>{fmtMoney(summary.sumTotalDiscount)}</b></span>
          </div>
        )}
        <div className="sp" />
        <button type="button" className="btn ghost sm" onClick={() => exportRowsToCsv('Crd_DealSerRO.csv', rows)}>Xuất CSV RO</button>
        <button type="button" className="btn sm" onClick={() => setShowForm(true)}>+ Tạo &amp; Quyết toán RO đa dòng</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Số RO</th><th>Đại lý</th><th>Hội viên</th><th>Số thẻ</th><th>Hạng DK</th>
              <th className="right">Tổng RO</th><th className="right">Điểm tích</th><th className="right">Chiết khấu</th><th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {rows.map(r => (
              <tr key={r.dealSerRONo} className="clickable" onClick={() => openDetail(r.dealSerRONo)}>
                <td className="mono"><b>{r.dealSerRONo}</b></td>
                <td className="mono">{r.dlCode}</td>
                <td className="mono">{r.memberNo}</td>
                <td className="mono">{r.cardNo}</td>
                <td><RankBadge rank={r.cardTypeExpect || r.cardTypeUse} /></td>
                <td className="right">{fmtMoney(r.totalAmountRO)}</td>
                <td className="right" style={{ color: 'var(--success)', fontWeight: 700 }}>+{fmtNum(r.pointTotal)}</td>
                <td className="right">{fmtMoney(r.totalDiscount)}</td>
                <td><StatusBadge value={r.dealSerROStatus} /></td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có phiếu RO.</td></tr>}
          </tbody>
        </table>
      </div>

      {showForm && (
        <DealSerRoCreateModal
          onClose={() => setShowForm(false)}
          onSaved={(roNo) => { setShowForm(false); flash(true, `Đã quyết toán RO ${roNo} thành công!`); load() }}
        />
      )}

      {detail && (
        <DetailDrawer title={`Chi tiết Quyết toán RO — ${detail.crd_DealSerRO?.dealSerRONo}`} subtitle={detail.crd_DealSerRO?.cardNo} narrow onClose={() => setDetail(null)}>
          <div className="dl">
            {Object.entries(detail.crd_DealSerRO || {}).map(([k, v]) => (
              <div className="dl-item" key={k}><span className="k">{k}</span><span className="v">{v ?? '—'}</span></div>
            ))}
          </div>
          <div className="section-h">Chi tiết Đối tượng Thanh toán ({(detail.lst_Crd_DealSerRODtl || []).length} dòng)</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Đối tượng TT</th><th className="right">Số tiền</th><th className="right">Điểm tích</th><th className="right">Chiết khấu</th></tr></thead>
              <tbody>
                {(detail.lst_Crd_DealSerRODtl || []).map((d, i) => (
                  <tr key={i}><td className="mono">{d.expenseType}</td><td className="right">{fmtMoney(d.amount)}</td><td className="right">{fmtNum(d.pointTotal)}</td><td className="right">{fmtMoney(d.discountAmount)}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="section-h">Voucher áp dụng ({(detail.lst_Crd_DealSerROVoucher || []).length} dòng)</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã Voucher</th><th className="right">Điểm sử dụng</th></tr></thead>
              <tbody>
                {(detail.lst_Crd_DealSerROVoucher || []).map((v, i) => (
                  <tr key={i}><td className="mono">{v.voucherNo}</td><td className="right">{fmtNum(v.pointVCUse)}</td></tr>
                ))}
                {(detail.lst_Crd_DealSerROVoucher || []).length === 0 && <tr><td colSpan={2} className="center muted">Không sử dụng voucher.</td></tr>}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}
    </div>
  )
}

function DealSerRoCreateModal({ onClose, onSaved }) {
  const [form, setForm] = useState({
    DealSerRONo: `RO-${Date.now().toString().slice(-6)}`,
    DLCode: 'DL001', MemberNo: 'HV000007', CardNo: 'HV000007-01',
    AmountUse: 0, FlagOnlyPoint: '0', FlagNoServiceTurn: '0', Remark: 'Quyết toán RO từ SPA'
  })
  const [dtls, setDtls] = useState([{ ExpenseType: 'ROREPAIR', Amount: 2500000 }])
  const [vouchers, setVouchers] = useState([])
  const [picker, setPicker] = useState(null) // { kind: 'expense'|'voucher', idx?: number }
  const [preview, setPreview] = useState(null)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const buildPayload = () => ({
    ...form,
    AmountUse: Number(form.AmountUse) || 0,
    Lst_Crd_DealSerRODtl: dtls.filter(d => d.ExpenseType).map(d => ({ ExpenseType: d.ExpenseType, Amount: Number(d.Amount) || 0 })),
    Lst_Crd_DealSerROVoucher: vouchers.filter(v => v.VoucherNo).map(v => ({ VoucherNo: v.VoucherNo, PointVCUse: Number(v.PointVCUse) || 0 }))
  })

  const runCalc = async () => {
    setErr('')
    try {
      const r = await api.dealSerRoCalc(buildPayload())
      setPreview(r.data?.crd_DealSerRO || r.data)
    } catch (e) { setErr(e.message) }
  }

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.dealSerRoAdd(buildPayload())
      onSaved(r.data?.crd_DealSerRO?.dealSerRONo || form.DealSerRONo)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Quyết toán Báo giá Dịch vụ RO đa dòng"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn info" onClick={runCalc}>Tính thử (Calc)</button>
          <button type="submit" form="ro-form" className="btn" disabled={saving}>{saving ? 'Đang quyết toán...' : 'Quyết toán (Add)'}</button>
        </>
      }
    >
      <form id="ro-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Số RO *</label><input value={form.DealSerRONo} onChange={e => setForm({ ...form, DealSerRONo: e.target.value })} required /></div>
          <PickerField label="Đại lý (DLCode)" type="dealer" required value={form.DLCode} onChange={v => setForm({ ...form, DLCode: v })} />
          <PickerField
            label="Hội viên (MemberNo)"
            type="activeMember"
            required
            value={form.MemberNo}
            onChange={v => setForm({ ...form, MemberNo: v })}
            onPickRow={row => setForm(p => ({ ...p, MemberNo: getPropCI(row, 'memberNo') || p.MemberNo, CardNo: getPropCI(row, 'cc_CardNo') || p.CardNo }))}
          />
          <PickerField label="Số thẻ (CardNo)" type="card" value={form.CardNo} onChange={v => setForm({ ...form, CardNo: v })} />
          <div><label>Tiền quy đổi từ điểm tiêu (VNĐ)</label><input type="number" value={form.AmountUse} onChange={e => setForm({ ...form, AmountUse: e.target.value })} /></div>
          <div className="row" style={{ alignItems: 'flex-end', paddingBottom: 6 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}>
              <input type="checkbox" checked={form.FlagOnlyPoint === '1'} onChange={e => setForm({ ...form, FlagOnlyPoint: e.target.checked ? '1' : '0' })} /> Chỉ tích điểm
            </label>
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}>
              <input type="checkbox" checked={form.FlagNoServiceTurn === '1'} onChange={e => setForm({ ...form, FlagNoServiceTurn: e.target.checked ? '1' : '0' })} /> Không tính lượt DV
            </label>
          </div>
        </div>

        <div className="section-h">
          <span>Chi tiết Đối tượng Thanh toán (Lst_Crd_DealSerRODtl)</span>
          <button type="button" className="btn ghost xs" onClick={() => setDtls(p => [...p, { ExpenseType: '', Amount: 0 }])}>+ Thêm dòng TT</button>
        </div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Đối tượng TT (ExpenseType) *</th><th>Giá trị sửa chữa (VNĐ)</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
            <tbody>
              {dtls.map((d, i) => (
                <tr key={i}>
                  <td>
                    <div className="picker-box">
                      <input value={d.ExpenseType} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, ExpenseType: e.target.value } : x))} placeholder="ROREPAIR" />
                      <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'expense', idx: i })}>Chọn</button>
                    </div>
                  </td>
                  <td><input type="number" value={d.Amount} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, Amount: e.target.value } : x))} /></td>
                  <td><button type="button" className="btn danger xs" disabled={dtls.length <= 1} onClick={() => setDtls(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="section-h">
          <span>Voucher áp dụng (Lst_Crd_DealSerROVoucher)</span>
          <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'voucher' })}>+ Chọn Voucher (Popup)</button>
        </div>
        {vouchers.length > 0 && (
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead><tr><th>Mã Voucher</th><th>Điểm Voucher sử dụng</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
              <tbody>
                {vouchers.map((v, i) => (
                  <tr key={i}>
                    <td className="mono">{v.VoucherNo}</td>
                    <td><input type="number" value={v.PointVCUse} onChange={e => setVouchers(p => p.map((x, idx) => idx === i ? { ...x, PointVCUse: e.target.value } : x))} /></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setVouchers(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {preview && (
          <div className="card" style={{ background: '#f8fafc', marginTop: 10 }}>
            <div className="section-h" style={{ marginTop: 0 }}>Kết quả Tính thử (Calc Preview)</div>
            <div className="dl" style={{ marginBottom: 0 }}>
              <div className="dl-item"><span className="k">Tổng RO</span><span className="v">{fmtMoney(preview.totalAmountRO)}</span></div>
              <div className="dl-item"><span className="k">Điểm tích dự kiến</span><span className="v" style={{ color: 'var(--success)' }}>+{fmtNum(preview.pointTotal)}</span></div>
              <div className="dl-item"><span className="k">Điểm xét hạng</span><span className="v">+{fmtNum(preview.pointRankTotal)}</span></div>
              <div className="dl-item"><span className="k">Chiết khấu</span><span className="v">{fmtMoney(preview.totalDiscount)}</span></div>
              <div className="dl-item"><span className="k">Hạng dự kiến</span><span className="v"><RankBadge rank={preview.cardTypeExpect} /></span></div>
            </div>
          </div>
        )}
      </form>

      {picker?.kind === 'expense' && (
        <PopupPickerModal
          type="expenseType"
          onClose={() => setPicker(null)}
          onSelect={(row) => {
            const code = getPropCI(row, 'expenseType')
            if (code) setDtls(p => p.map((x, idx) => idx === picker.idx ? { ...x, ExpenseType: code } : x))
          }}
        />
      )}
      {picker?.kind === 'voucher' && (
        <PopupPickerModal
          type="memberVoucher"
          onClose={() => setPicker(null)}
          onSelect={(row) => {
            const vno = getPropCI(row, 'voucherNo')
            const lim = getPropCI(row, 'pointVCLimit') || getPropCI(row, 'pointVCRemain') || 100
            if (vno) setVouchers(p => [...p, { VoucherNo: vno, PointVCUse: lim }])
          }}
        />
      )}
    </Modal>
  )
}

function BatchPointTab({ flash }) {
  const [addCands, setAddCands] = useState([])
  const [bdayCands, setBdayCands] = useState([])

  const load = async () => {
    try {
      const [a, b] = await Promise.all([
        api.call('/api/crd-member-perform-addpoint/list', 'GET'),
        api.call('/api/crd-member-perform-birthday/list', 'GET')
      ])
      setAddCands(a.data?.lst_Crd_Member_Candidates || [])
      setBdayCands(b.data?.lst_Mst_BirthPolicy || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load() }, [])

  const runAddPoint = async () => {
    try {
      const r = await api.call('/api/crd-member-perform-addpoint/run', 'POST', {})
      flash(true, `Đã quét tích điểm mua xe: tạo ${(r.data?.lst_Created || []).length} giao dịch!`)
      load()
    } catch (e) { flash(false, e.message) }
  }

  const runBdayPoint = async () => {
    try {
      const r = await api.call('/api/crd-member-perform-birthday/run-point', 'POST', {})
      flash(true, `Đã tặng điểm sinh nhật: tạo ${(r.data?.lst_Created || []).length} giao dịch!`)
      load()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="form-grid">
      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Quét Tích điểm Mua xe</h3>
          <button type="button" className="btn sm" onClick={runAddPoint}>Chạy quét ngay</button>
        </div>
        <div className="muted">Ứng viên chờ tích điểm mua xe: <b>{addCands.length}</b> hội viên</div>
      </div>
      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Quét Tặng điểm Sinh nhật</h3>
          <button type="button" className="btn sm" onClick={runBdayPoint}>Chạy tặng điểm SN</button>
        </div>
        <div className="muted">Chính sách sinh nhật hiệu lực: <b>{bdayCands.length}</b> chính sách</div>
      </div>
    </div>
  )
}
