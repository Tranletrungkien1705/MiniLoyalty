import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { api, fmtDate, fmtDateTime, fmtMoney, fmtNum, todayIso } from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

const MEMBER_STEPS = ['Khởi tạo', 'Đại lý duyệt', 'HTV duyệt', 'Kích hoạt thẻ']
function memberStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH' || s === 'APPROVE') return 4
  if (s === 'APPROVE2') return 2
  if (s === 'APPROVE1') return 1
  return 0
}

const PRM_STEPS = ['Khởi tạo', 'Phê duyệt (A)', 'Hiệu lực (F)']
function prmStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH') return 3
  if (s === 'APPROVE') return 2
  if (s === 'PENDING') return 1
  return 0
}

function PageHeader({ backTo, backLabel, title, subtitle, badges, actions }) {
  const nav = useNavigate()
  return (
    <div className="card" style={{ marginBottom: 14 }}>
      <div className="row" style={{ justifyContent: 'space-between', alignItems: 'flex-start', gap: 12, flexWrap: 'wrap' }}>
        <div style={{ minWidth: 0, flex: '1 1 360px' }}>
          <button type="button" className="btn ghost xs" style={{ marginBottom: 8 }} onClick={() => nav(backTo)}>
            ← {backLabel}
          </button>
          <div className="row" style={{ gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
            <h1 className="card-title" style={{ margin: 0, fontSize: 20 }}>{title}</h1>
            {badges}
          </div>
          {subtitle && <div className="muted" style={{ marginTop: 4, fontSize: 12.5 }}>{subtitle}</div>}
        </div>
        {actions && (
          <div className="row" style={{ gap: 8, flexWrap: 'wrap', justifyContent: 'flex-end' }}>
            {actions}
          </div>
        )}
      </div>
    </div>
  )
}

/* ============================================================================
   1. /ro-settlements/new — Tạo & Quyết toán Dịch vụ RO đa dòng toàn trang
   ============================================================================ */
export function RoSettlementCreatePage() {
  const nav = useNavigate()
  const [sp] = useSearchParams()
  const [form, setForm] = useState({
    DealSerRONo: `RO-${Date.now().toString().slice(-6)}`,
    IdempotencyKey: `IDEM-${Date.now()}-${Math.random().toString(36).slice(2, 7).toUpperCase()}`,
    DLCode: sp.get('dlCode') || 'DL001',
    MemberNo: sp.get('memberNo') || 'HV000007',
    CardNo: sp.get('cardNo') || 'HV000007-01',
    AmountUse: 0,
    FlagOnlyPoint: '0',
    FlagNoServiceTurn: '0',
    Remark: 'Quyết toán RO từ không gian toàn trang'
  })
  const [dtls, setDtls] = useState([{ ExpenseType: 'ROREPAIR', Amount: 2500000 }])
  const [vouchers, setVouchers] = useState([])
  const [picker, setPicker] = useState(null)
  const [preview, setPreview] = useState(null)
  const [msg, setMsg] = useState(null)
  const [saving, setSaving] = useState(false)

  const buildPayload = () => ({
    ...form,
    AmountUse: Number(form.AmountUse) || 0,
    Lst_Crd_DealSerRODtl: dtls.filter(d => d.ExpenseType).map(d => ({ ExpenseType: d.ExpenseType, Amount: Number(d.Amount) || 0 })),
    Lst_Crd_DealSerROVoucher: vouchers.filter(v => v.VoucherNo).map(v => ({ VoucherNo: v.VoucherNo, PointVCUse: Number(v.PointVCUse) || 0 }))
  })

  const totalRawAmount = useMemo(() => dtls.reduce((acc, d) => acc + (Number(d.Amount) || 0), 0), [dtls])
  const totalVoucherPts = useMemo(() => vouchers.reduce((acc, v) => acc + (Number(v.PointVCUse) || 0), 0), [vouchers])

  const runCalc = async () => {
    setMsg(null)
    try {
      const r = await api.dealSerRoCalc(buildPayload())
      setPreview(r.data?.crd_DealSerRO || r.data)
      setMsg({ ok: true, text: 'Đã tính thử điểm tích, chiết khấu và hạng dự kiến!' })
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    }
  }

  const submit = async (e) => {
    e?.preventDefault()
    setMsg(null)
    setSaving(true)
    try {
      const r = await api.dealSerRoAdd(buildPayload())
      const roNo = r.data?.crd_DealSerRO?.dealSerRONo || form.DealSerRONo
      nav(`/ro-settlements/${encodeURIComponent(roNo)}`, { replace: true })
    } catch (ex) {
      setMsg({ ok: false, text: ex.message })
    } finally {
      setSaving(false)
    }
  }

  return (
    <form onSubmit={submit}>
      <PageHeader
        backTo="/transactions?tab=ro"
        backLabel="Danh sách Quyết toán RO"
        title="Tạo & Quyết toán Lệnh Sửa Chữa RO đa dòng"
        subtitle="Ghi nhận đa dòng đối tượng thanh toán, áp E-Voucher hội viên, quy đổi điểm tiêu và tính thử hạng thẻ trước khi chốt sổ."
        badges={<span className="pill">Idempotency: {form.IdempotencyKey}</span>}
        actions={
          <>
            <button type="button" className="btn ghost sm" onClick={() => nav('/transactions?tab=ro')}>Hủy bỏ</button>
            <button type="button" className="btn info sm" onClick={runCalc}>Tính thử (Calc)</button>
            <button type="submit" className="btn sm" disabled={saving}>{saving ? 'Đang quyết toán...' : 'Chốt Quyết toán RO'}</button>
          </>
        }
      />

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 2fr) minmax(290px, 1fr)', gap: 14, alignItems: 'start' }}>
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header"><h2 className="card-title">1. Thông tin Lệnh sửa chữa &amp; Hội viên</h2></div>
          <div className="form-grid">
            <div><label>Số RO *</label><input value={form.DealSerRONo} onChange={e => setForm({ ...form, DealSerRONo: e.target.value })} required /></div>
            <PickerField label="Đại lý (DLCode)" type="dealer" required value={form.DLCode} onChange={v => setForm({ ...form, DLCode: v })} />
            <PickerField
              label="Hội viên"
              type="activeMember"
              required
              value={form.MemberNo}
              onChange={v => setForm({ ...form, MemberNo: v })}
              onPickRow={row => setForm(p => ({ ...p, MemberNo: getPropCI(row, 'memberNo') || p.MemberNo, CardNo: getPropCI(row, 'cc_CardNo') || p.CardNo }))}
            />
            <PickerField label="Số thẻ" type="card" value={form.CardNo} onChange={v => setForm({ ...form, CardNo: v })} />
            <div><label>Tiền quy đổi từ điểm tiêu (VNĐ)</label><input type="number" min="0" value={form.AmountUse} onChange={e => setForm({ ...form, AmountUse: e.target.value })} /></div>
            <div><label>Diễn giải / Ghi chú</label><input value={form.Remark} onChange={e => setForm({ ...form, Remark: e.target.value })} /></div>
          </div>
          <div className="row" style={{ gap: 16, marginTop: 10 }}>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
              <input type="checkbox" checked={form.FlagOnlyPoint === '1'} onChange={e => setForm({ ...form, FlagOnlyPoint: e.target.checked ? '1' : '0' })} />
              <span>Chỉ tích điểm (không giảm giá trực tiếp)</span>
            </label>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
              <input type="checkbox" checked={form.FlagNoServiceTurn === '1'} onChange={e => setForm({ ...form, FlagNoServiceTurn: e.target.checked ? '1' : '0' })} />
              <span>Không tính lượt dịch vụ vào xét hạng</span>
            </label>
          </div>

          <div className="section-h">
            <span>2. Chi tiết Đối tượng Thanh toán ({dtls.length} dòng)</span>
            <button type="button" className="btn ghost xs" onClick={() => setDtls(p => [...p, { ExpenseType: '', Amount: 0 }])}>+ Thêm dòng TT</button>
          </div>
          <div className="table-wrap" style={{ marginBottom: 14 }}>
            <table data-no-row-detail="true">
              <thead><tr><th>Đối tượng TT *</th><th>Giá trị sửa chữa (VNĐ)</th><th style={{ width: 64 }}>Xóa</th></tr></thead>
              <tbody>
                {dtls.map((d, i) => (
                  <tr key={i}>
                    <td>
                      <div className="picker-box">
                        <input value={d.ExpenseType} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, ExpenseType: e.target.value } : x))} placeholder="ROREPAIR" />
                        <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'expense', idx: i })}>Chọn</button>
                      </div>
                    </td>
                    <td><input type="number" min="0" value={d.Amount} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, Amount: e.target.value } : x))} /></td>
                    <td><button type="button" className="btn danger xs" disabled={dtls.length <= 1} onClick={() => setDtls(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="section-h">
            <span>3. Voucher Hội viên áp dụng ({vouchers.length})</span>
            <button type="button" className="btn ghost xs" onClick={() => setPicker({ kind: 'voucher' })}>+ Chọn Voucher (Popup)</button>
          </div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>Mã Voucher</th><th>Điểm Voucher sử dụng</th><th style={{ width: 64 }}>Xóa</th></tr></thead>
              <tbody>
                {vouchers.map((v, i) => (
                  <tr key={i}>
                    <td className="mono"><b>{v.VoucherNo}</b></td>
                    <td><input type="number" min="0" value={v.PointVCUse} onChange={e => setVouchers(p => p.map((x, idx) => idx === i ? { ...x, PointVCUse: e.target.value } : x))} /></td>
                    <td><button type="button" className="btn danger xs" onClick={() => setVouchers(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                  </tr>
                ))}
                {vouchers.length === 0 && <tr><td colSpan={3} className="center muted">Chưa chọn Voucher áp dụng.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header"><h2 className="card-title">Tổng hợp &amp; Tính thử (Calc Preview)</h2></div>
          <div className="dl" style={{ gridTemplateColumns: '1fr', marginBottom: 12 }}>
            <div className="dl-item"><span className="k">Tổng giá trị dòng TT</span><span className="v tnum">{fmtMoney(totalRawAmount)}</span></div>
            <div className="dl-item"><span className="k">Tiêu điểm trực tiếp</span><span className="v tnum">{fmtMoney(form.AmountUse)}</span></div>
            <div className="dl-item"><span className="k">Tổng điểm Voucher áp dụng</span><span className="v tnum">{fmtNum(totalVoucherPts)} điểm</span></div>
          </div>

          {preview ? (
            <div style={{ background: '#f8fafc', border: '1px solid var(--border)', borderRadius: 10, padding: 12 }}>
              <div style={{ fontWeight: 700, marginBottom: 8, color: 'var(--brand)' }}>Kết quả Calc từ Engine Loyalty</div>
              <div className="dl" style={{ gridTemplateColumns: '1fr', marginBottom: 0 }}>
                <div className="dl-item"><span className="k">Tổng RO hợp lệ</span><span className="v tnum">{fmtMoney(preview.totalAmountRO)}</span></div>
                <div className="dl-item"><span className="k">Điểm tích dự kiến</span><span className="v tnum" style={{ color: 'var(--success)' }}>+{fmtNum(preview.pointTotal)} điểm</span></div>
                <div className="dl-item"><span className="k">Điểm xét hạng</span><span className="v tnum">+{fmtNum(preview.pointRankTotal)}</span></div>
                <div className="dl-item"><span className="k">Chiết khấu hạng thẻ</span><span className="v tnum">{fmtMoney(preview.totalDiscount)}</span></div>
                <div className="dl-item"><span className="k">Hạng dự kiến sau RO</span><span className="v"><RankBadge rank={preview.cardTypeExpect} /></span></div>
              </div>
            </div>
          ) : (
            <div className="muted" style={{ fontSize: 12.5, padding: 12, background: '#f8fafc', borderRadius: 8, border: '1px dashed var(--border)' }}>
              Nhấn <b>Tính thử (Calc)</b> để xem trước số điểm tích, chiết khấu và hạng thẻ dự kiến trước khi chốt sổ RO.
            </div>
          )}
        </div>
      </div>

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
    </form>
  )
}

/* ============================================================================
   2. /ro-settlements/:no — Chi tiết Quyết toán RO & Kiểm soát Hủy 4 mắt
   ============================================================================ */
export function RoSettlementDetailPage() {
  const { no } = useParams()
  const nav = useNavigate()
  const [detail, setDetail] = useState(null)
  const [voidReqs, setVoidReqs] = useState([])
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)
  const [voidReason, setVoidReason] = useState('ERR_BILLING')
  const [voidRemark, setVoidRemark] = useState('')

  const currentUserCode = useMemo(() => {
    try { return JSON.parse(localStorage.getItem('ml_user') || '{}')?.userCode || 'admin@htv.vn' }
    catch { return 'admin@htv.vn' }
  }, [])

  const decodedNo = decodeURIComponent(no || '').trim()

  const load = useCallback(async () => {
    setLoading(true)
    try {
      const [r, v] = await Promise.all([
        api.dealSerRoDetail(decodedNo),
        api.roVoidRequests({ page: 1, pageSize: 50 })
      ])
      setDetail(r.data || null)
      setVoidReqs((v.items || []).filter(x => String(x.refNo || '').toUpperCase() === decodedNo.toUpperCase()))
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setLoading(false)
    }
  }, [decodedNo])

  useEffect(() => { load() }, [load])

  const hdr = detail?.crd_DealSerRO
  const dtlRows = detail?.lst_Crd_DealSerRODtl || []
  const vcRows = detail?.lst_Crd_DealSerROVoucher || []

  useVinaPageExport(
    hdr
      ? {
          label: `Quyết toán RO ${hdr.dealSerRONo}`,
          onExcel: () => api.exportTableXlsx({
            title: `CHI TIẾT QUYẾT TOÁN RO ${hdr.dealSerRONo}`,
            sheetName: 'RODetail',
            fileName: `ro-${hdr.dealSerRONo}.xlsx`,
            columns: [
              { header: 'Đối tượng TT', key: 'expenseType', width: 20 },
              { header: 'Số tiền (đ)', key: 'amount', width: 18, align: 'right' },
              { header: 'Điểm tích', key: 'pointTotal', width: 14, align: 'right' },
              { header: 'Chiết khấu (đ)', key: 'discountAmount', width: 18, align: 'right' }
            ],
            rows: dtlRows
          }),
          onPdf: () => api.exportTablePdf({
            title: `PHIẾU QUYẾT TOÁN DỊCH VỤ RO ${hdr.dealSerRONo}`,
            subtitle: `Hội viên ${hdr.memberNo} · Thẻ ${hdr.cardNo} · Đại lý ${hdr.dlCode}`,
            fileName: `ro-${hdr.dealSerRONo}.pdf`,
            columns: [
              { header: 'Đối tượng TT', key: 'expenseType', width: 20 },
              { header: 'Số tiền', key: 'amount', width: 18, align: 'right' },
              { header: 'Điểm tích', key: 'pointTotal', width: 14, align: 'right' },
              { header: 'Chiết khấu', key: 'discountAmount', width: 18, align: 'right' }
            ],
            rows: dtlRows
          })
        }
      : null,
    [hdr, dtlRows]
  )

  const requestVoid = async () => {
    try {
      await api.roVoidRequest({
        dealSerRONo: decodedNo,
        reasonCode: voidReason,
        remark: voidRemark || `Đề xuất hủy RO ${decodedNo}`,
        makerUserCode: currentUserCode
      })
      setMsg({ ok: true, text: `Đã gửi đề xuất hủy RO ${decodedNo} vào hàng đợi Checker 4 mắt!` })
      setVoidRemark('')
      load()
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const handleVoidApproval = async (adj, approve) => {
    try {
      if (approve) {
        await api.roVoidApprove({ adjId: adj.adjId, checkerUserCode: currentUserCode, remark: 'Duyệt hủy RO từ trang chi tiết' })
        setMsg({ ok: true, text: `Đã duyệt hủy RO ${adj.refNo} & hoàn tác sổ cái điểm/voucher!` })
      } else {
        await api.roVoidReject({ adjId: adj.adjId, checkerUserCode: currentUserCode, remark: 'Từ chối hủy RO' })
        setMsg({ ok: true, text: `Đã từ chối phiếu hủy ${adj.adjCode}.` })
      }
      load()
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  if (loading && !hdr) return <div className="card muted">Đang tải chi tiết Quyết toán RO {decodedNo}…</div>
  if (!hdr) {
    return (
      <div className="card">
        <Flash msg={msg || { ok: false, text: `Không tìm thấy phiếu Quyết toán RO "${decodedNo}".` }} />
        <button type="button" className="btn sm" onClick={() => nav('/transactions?tab=ro')}>← Quay lại danh sách RO</button>
      </div>
    )
  }

  return (
    <>
      <PageHeader
        backTo="/transactions?tab=ro"
        backLabel="Danh sách Quyết toán RO"
        title={`Quyết toán Dịch vụ RO — ${hdr.dealSerRONo}`}
        subtitle={`Đại lý: ${hdr.dlCode} · Hội viên: ${hdr.memberNo} · Số thẻ: ${hdr.cardNo || '—'} · Ngày tạo: ${fmtDateTime(hdr.createDTimeUTC)}`}
        badges={
          <>
            <StatusBadge value={hdr.dealSerROStatus} />
            <RankBadge rank={hdr.cardTypeExpect || hdr.cardTypeUse} />
          </>
        }
        actions={
          <>
            {hdr.memberNo && (
              <button type="button" className="btn ghost sm" onClick={() => nav(`/members/${encodeURIComponent(hdr.memberNo)}`)}>
                Hồ sơ Hội viên {hdr.memberNo} ›
              </button>
            )}
            <button type="button" className="btn sm" onClick={() => nav('/ro-settlements/new')}>
              + Tạo phiếu RO mới
            </button>
          </>
        }
      />

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="kpi-grid" style={{ marginBottom: 14 }}>
        <div className="kpi"><span className="kpi-label">Tổng giá trị RO</span><div className="kpi-val tnum">{fmtMoney(hdr.totalAmountRO)}</div></div>
        <div className="kpi"><span className="kpi-label">Điểm tích thưởng</span><div className="kpi-val tnum" style={{ color: 'var(--success)' }}>+{fmtNum(hdr.pointTotal)}</div></div>
        <div className="kpi"><span className="kpi-label">Điểm xét hạng</span><div className="kpi-val tnum">+{fmtNum(hdr.pointRankTotal)}</div></div>
        <div className="kpi"><span className="kpi-label">Tổng chiết khấu</span><div className="kpi-val tnum">{fmtMoney(hdr.totalDiscount)}</div></div>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))', gap: 14, marginBottom: 14 }}>
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header"><h2 className="card-title">Chi tiết Đối tượng Thanh toán ({dtlRows.length} dòng)</h2></div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>Đối tượng TT</th><th className="right">Số tiền</th><th className="right">Điểm tích</th><th className="right">Chiết khấu</th></tr></thead>
              <tbody>
                {dtlRows.map((d, i) => (
                  <tr key={i}>
                    <td className="mono"><b>{d.expenseType}</b></td>
                    <td className="right tnum">{fmtMoney(d.amount)}</td>
                    <td className="right tnum" style={{ color: 'var(--success)', fontWeight: 700 }}>+{fmtNum(d.pointTotal)}</td>
                    <td className="right tnum">{fmtMoney(d.discountAmount)}</td>
                  </tr>
                ))}
                {dtlRows.length === 0 && <tr><td colSpan={4} className="center muted">Không có dòng chi tiết.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header"><h2 className="card-title">Voucher áp dụng &amp; Thông số RO ({vcRows.length})</h2></div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table data-no-row-detail="true">
              <thead><tr><th>Mã Voucher</th><th className="right">Điểm sử dụng</th></tr></thead>
              <tbody>
                {vcRows.map((v, i) => (
                  <tr key={i}><td className="mono"><b>{v.voucherNo}</b></td><td className="right tnum">{fmtNum(v.pointVCUse)}</td></tr>
                ))}
                {vcRows.length === 0 && <tr><td colSpan={2} className="center muted">Không sử dụng Voucher cho RO này.</td></tr>}
              </tbody>
            </table>
          </div>
          <div className="dl" style={{ marginBottom: 0 }}>
            <div className="dl-item"><span className="k">Tiền tiêu từ điểm</span><span className="v tnum">{fmtMoney(hdr.amountUse)}</span></div>
            <div className="dl-item"><span className="k">Hạng hiện tại / Dự kiến</span><span className="v">{hdr.cardTypeUse || '—'} → {hdr.cardTypeExpect || '—'}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{hdr.remark || '—'}</span></div>
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h2 className="card-title">Kiểm soát Hủy RO 4 mắt (Maker ≠ Checker · {voidReqs.length} phiếu)</h2>
        </div>
        {hdr.dealSerROStatus !== 'VOIDED' && (
          <div style={{ background: '#f8fafc', border: '1px solid var(--border)', borderRadius: 10, padding: 12, marginBottom: 12 }}>
            <div className="form-grid">
              <div>
                <label>Mã lý do hủy</label>
                <select value={voidReason} onChange={e => setVoidReason(e.target.value)}>
                  <option value="ERR_BILLING">ERR_BILLING — Sai lệch hóa đơn xưởng</option>
                  <option value="DUP_RO">DUP_RO — Trùng lặp lệnh sửa chữa</option>
                  <option value="CUST_CANCEL">CUST_CANCEL — Khách hàng hủy lệnh</option>
                </select>
              </div>
              <div>
                <label>Ghi chú đề xuất hủy</label>
                <input value={voidRemark} onChange={e => setVoidRemark(e.target.value)} placeholder="Nhập lý do chi tiết..." />
              </div>
            </div>
            <div style={{ marginTop: 10 }}>
              <button type="button" className="btn warning sm" onClick={requestVoid}>Gửi Đề xuất Hủy RO (Maker)</button>
            </div>
          </div>
        )}
        <div className="table-wrap">
          <table data-no-row-detail="true">
            <thead><tr><th>Mã phiếu</th><th>Lý do</th><th>Maker</th><th>Checker</th><th>Trạng thái</th><th>Thao tác duyệt</th></tr></thead>
            <tbody>
              {voidReqs.map(v => (
                <tr key={v.adjId}>
                  <td className="mono"><b>{v.adjCode}</b></td>
                  <td>{v.reasonCode} · {v.remark}</td>
                  <td className="mono">{v.makerUserCode}</td>
                  <td className="mono">{v.checkerUserCode || '—'}</td>
                  <td><StatusBadge value={v.status} /></td>
                  <td>
                    {v.status === 'PENDING' && (
                      <div className="row" style={{ gap: 6 }}>
                        <button type="button" className="btn success xs" onClick={() => handleVoidApproval(v, true)}>Duyệt hủy RO</button>
                        <button type="button" className="btn danger xs" onClick={() => handleVoidApproval(v, false)}>Từ chối</button>
                      </div>
                    )}
                  </td>
                </tr>
              ))}
              {voidReqs.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có yêu cầu hủy nào cho RO {decodedNo}.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>
    </>
  )
}

/* ============================================================================
   3. /members/:memberNo — Hồ sơ Hội viên 360 toàn trang (3 Tabs)
   ============================================================================ */
export function Member360Page() {
  const { memberNo } = useParams()
  const nav = useNavigate()
  const [sp, setSp] = useSearchParams()
  const initTab = sp.get('tab') || 'profile'
  const [tab, setTab] = useState(['profile', 'points', 'ro'].includes(initTab) ? initTab : 'profile')

  const decodedNo = decodeURIComponent(memberNo || '').trim()
  const [member, setMember] = useState(null)
  const [cardDetail, setCardDetail] = useState(null)
  const [policies, setPolicies] = useState([])
  const [rankHistory, setRankHistory] = useState([])
  const [pointsRows, setPointsRows] = useState([])
  const [fifoData, setFifoData] = useState(null)
  const [vouchers, setVouchers] = useState([])
  const [voucherTxs, setVoucherTxs] = useState([])
  const [promoEligible, setPromoEligible] = useState([])
  const [roRows, setRoRows] = useState([])
  const [serviceTurns, setServiceTurns] = useState([])
  const [discounts, setDiscounts] = useState([])
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)

  const [editForm, setEditForm] = useState(null)
  const [txForm, setTxForm] = useState({ DealPointType: 'POINTINCREASE', AmountChTotal: 1500000, PointRef: 0, DLCode: 'DL001', Remark: 'Tích điểm nhanh từ Hồ sơ 360' })
  const [vcForm, setVcForm] = useState({ VoucherName: 'Voucher Tri ân Dịch vụ 3S', PointVCInit: 500, PointVCLimit: 500, EffDateEnd: '2027-12-31' })

  const switchTab = (t) => {
    setTab(t)
    setSp({ tab: t }, { replace: true })
  }

  const loadAll = useCallback(async () => {
    if (!decodedNo) return
    setLoading(true)
    try {
      // Phase 1: Load core member & card immediately so Member 360 renders without blocking on 12 endpoints
      const [memRes, cardsRes, polRes] = await Promise.allSettled([
        api.crdMembersSearch({ MemberNo: decodedNo, Ft_PageIndex: 0, Ft_PageSize: 10 }),
        api.crdCardsSearch({ MemberNo: decodedNo, Ft_PageIndex: 0, Ft_PageSize: 10 }),
        api.rankPolicies()
      ])

      const foundMem = memRes.status === 'fulfilled'
        ? (memRes.value?.items || []).find(m => String(m.memberNo || '').toLowerCase() === decodedNo.toLowerCase()) || (memRes.value?.items || [])[0]
        : null
      setMember(foundMem)
      if (foundMem) {
        setEditForm({
          MemberNo: foundMem.memberNo,
          MemberName: foundMem.memberName || '',
          PhoneNo: foundMem.phoneNo || '',
          IDCardNo: foundMem.idCardNo || '',
          MemAddress: foundMem.memAddress || '',
          CarNo: foundMem.carNo || '',
          ModelName: foundMem.modelName || '',
          Remark: foundMem.remark || ''
        })
      }
      if (polRes.status === 'fulfilled') setPolicies(polRes.value?.items || [])
      const cardList = cardsRes.status === 'fulfilled' ? (cardsRes.value?.items || []) : []
      if (cardList.length > 0) {
        setCardDetail(cardList.find(c => String(c.cardStatus).toUpperCase() === 'APPROVE') || cardList[0])
      }
      setLoading(false)

      // Phase 2: Load detail card + ledger, FIFO, vouchers, RO & rank history in parallel
      const targetCard = foundMem?.cc_CardNo || cardList.find(c => String(c.cardStatus).toUpperCase() === 'APPROVE')?.cardNo || cardList[0]?.cardNo
      const [cardDetR, txR, fifoR, vcR, vcTxR, promoR, roR, svcR, discR, rankR] = await Promise.allSettled([
        targetCard ? api.crdCardDetailMember(decodedNo, targetCard) : Promise.resolve(null),
        api.crdTxSearch({ MemberNo: decodedNo, Ft_PageIndex: 0, Ft_PageSize: 50 }),
        api.fifoSummary({ memberNo: decodedNo }),
        api.memberVoucherList({ MemberNo: decodedNo }),
        api.memberVoucherTxSearch({ MemberNo: decodedNo }),
        api.dealUsePromoForMember({ MemberNo: decodedNo }),
        api.dealSerRoSearch({ MemberNo: decodedNo }),
        api.crdTxServiceTurn({ MemberNo: decodedNo }),
        api.memberDiscountTxSearch({ MemberNo: decodedNo }),
        api.crdCardRankForMember({ MemberNo: decodedNo })
      ])

      if (cardDetR.status === 'fulfilled' && cardDetR.value?.data?.crd_Card) {
        setCardDetail(cardDetR.value.data.crd_Card)
      }
      if (txR.status === 'fulfilled') setPointsRows(txR.value?.items || [])
      if (fifoR.status === 'fulfilled') setFifoData(fifoR.value || null)
      if (vcR.status === 'fulfilled') setVouchers(vcR.value?.items || [])
      if (vcTxR.status === 'fulfilled') setVoucherTxs(vcTxR.value?.items || [])
      if (promoR.status === 'fulfilled') setPromoEligible(promoR.value?.data?.lst_Crd_DealUsePromotionDtl || [])
      if (roR.status === 'fulfilled') setRoRows(roR.value?.data?.lst_Crd_DealSerRO || [])
      if (svcR.status === 'fulfilled') setServiceTurns(svcR.value?.items || [])
      if (discR.status === 'fulfilled') setDiscounts(discR.value?.items || [])
      if (rankR.status === 'fulfilled') setRankHistory(rankR.value?.data?.lst_Crd_CardRank || [])
    } finally {
      setLoading(false)
    }
  }, [decodedNo])

  useEffect(() => { loadAll() }, [loadAll])

  useVinaPageExport(
    member
      ? {
          label: `Hội viên ${member.memberNo} — ${member.memberName}`,
          onExcel: () => api.exportTableXlsx({
            title: `SAO KÊ ĐIỂM HỘI VIÊN ${member.memberNo} (${member.memberName})`,
            sheetName: 'SaoKeHoiVien',
            fileName: `hoi-vien-${member.memberNo}.xlsx`,
            columns: [
              { header: 'Mã GD', key: 'refNo', width: 18 },
              { header: 'Số thẻ', key: 'cardNo', width: 16 },
              { header: 'Loại GD', key: 'dealPointType', width: 16 },
              { header: 'Số tiền (đ)', key: 'amountChTotal', width: 16, align: 'right' },
              { header: 'Điểm ±', key: 'pointChTotal', width: 14, align: 'right' },
              { header: 'Đại lý', key: 'dlCode', width: 12 },
              { header: 'Thời gian', key: 'createDTimeUTC', width: 20 }
            ],
            rows: pointsRows
          }),
          onPdf: () => api.exportMemberCardPdf(member.memberNo)
        }
      : null,
    [member, pointsRows]
  )

  const act = async (fn, okText) => {
    try {
      await fn()
      setMsg({ ok: true, text: okText })
      await loadAll()
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  const saveMember = async () => {
    if (!editForm || !member) return
    await act(
      () => (member.regisStatus === 'PENDING' ? api.crdMemberUpdate(editForm) : api.crdMemberUpdateInfor(editForm)),
      `Đã cập nhật thông tin hội viên ${member.memberNo}!`
    )
  }

  const submitQuickTx = async () => {
    const cardNo = cardDetail?.cardNo || member?.cc_CardNo
    if (!cardNo) {
      setMsg({ ok: false, text: 'Hội viên chưa có kỳ thẻ hoạt động để phát sinh điểm.' })
      return
    }
    await act(
      () => api.crdTxCreate({
        CardNo: cardNo,
        DealPointType: txForm.DealPointType,
        AmountChTotal: Number(txForm.AmountChTotal) || 0,
        PointRef: Number(txForm.PointRef) || 0,
        DLCode: txForm.DLCode || member?.dlCodeRegis || 'DL001',
        Remark: txForm.Remark
      }),
      'Đã ghi nhận giao dịch điểm vào sổ cái!'
    )
  }

  const issueQuickVoucher = async () => {
    await act(
      () => api.memberVoucherIssue({
        MemberNo: member.memberNo,
        CardNo: cardDetail?.cardNo || member.cc_CardNo || '',
        VoucherName: vcForm.VoucherName,
        PointVCInit: Number(vcForm.PointVCInit) || 500,
        PointVCLimit: Number(vcForm.PointVCLimit) || 500,
        EffDateStart: todayIso(),
        EffDateEnd: vcForm.EffDateEnd || '2027-12-31'
      }),
      `Đã phát hành Voucher cho hội viên ${member.memberNo}!`
    )
  }

  if (loading && !member) return <div className="card muted">Đang tải Hồ sơ Hội viên 360 ({decodedNo})…</div>
  if (!member) {
    return (
      <div className="card">
        <Flash msg={{ ok: false, text: `Không tìm thấy hội viên "${decodedNo}".` }} />
        <button type="button" className="btn sm" onClick={() => nav('/crd-members')}>← Quay lại danh sách Hội viên</button>
      </div>
    )
  }

  const cardNo = cardDetail?.cardNo || member.cc_CardNo || 'Chưa cấp thẻ'
  const availPts = cardDetail?.pointAvail ?? member.pointAvail ?? 0
  const rankPts = cardDetail?.pointCardRank ?? member.pointCardRank ?? 0
  const currentRank = cardDetail?.cardTypeUse || member.cardTypeUse || 'I'

  return (
    <>
      <PageHeader
        backTo="/crd-members"
        backLabel="Danh sách Hội viên Loyalty"
        title={`${member.memberNo} — ${member.memberName}`}
        subtitle={`Kỳ thẻ: ${cardNo} · SĐT: ${member.phoneNo || '—'} · Xe: ${member.carNo || '—'} (${member.modelName || member.modelCode || '—'}) · Đại lý: ${member.dlCodeRegis || '—'}`}
        badges={
          <>
            <RankBadge rank={currentRank} />
            <StatusBadge value={member.regisStatus} />
            <StatusBadge value={member.memberStatus} />
          </>
        }
        actions={
          <>
            {member.regisStatus === 'PENDING' && (
              <button type="button" className="btn info sm" onClick={() => act(() => api.crdMemberApproveByDealer({ MemberNo: member.memberNo, Remark: 'Duyệt ĐL' }), `Đã duyệt cấp Đại lý cho ${member.memberNo}!`)}>Duyệt Đại lý</button>
            )}
            {member.regisStatus === 'APPROVE1' && (
              <button type="button" className="btn warning sm" onClick={() => act(() => api.crdMemberApprove({ MemberNo: member.memberNo, Remark: 'Duyệt HTV' }), `Đã duyệt cấp HTV cho ${member.memberNo}!`)}>Duyệt HTV</button>
            )}
            {member.regisStatus === 'APPROVE2' && (
              <button type="button" className="btn success sm" onClick={() => act(() => api.crdMemberFinish({ MemberNo: member.memberNo, Remark: 'Hoàn tất' }), `Đã kích hoạt thẻ cho ${member.memberNo}!`)}>Hoàn tất &amp; Kích hoạt</button>
            )}
            <button type="button" className="btn ghost sm" onClick={() => api.exportMemberCardPdf(member.memberNo).catch(e => setMsg({ ok: false, text: e.message }))}>
              In Sao kê / Thẻ PDF
            </button>
            <button
              type="button"
              className="btn sm"
              onClick={() => nav(`/ro-settlements/new?memberNo=${encodeURIComponent(member.memberNo)}&cardNo=${encodeURIComponent(cardDetail?.cardNo || member.cc_CardNo || '')}&dlCode=${encodeURIComponent(member.dlCodeRegis || 'DL001')}`)}
            >
              + Quyết toán RO
            </button>
          </>
        }
      />

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="card" style={{ marginBottom: 14 }}>
        <WorkflowStepper steps={MEMBER_STEPS} currentIdx={memberStepIndex(member.regisStatus)} />
        <div className="kpi-grid" style={{ marginBottom: 0 }}>
          <div className="kpi">
            <span className="kpi-label">Điểm khả dụng</span>
            <div className="kpi-val tnum" style={{ color: 'var(--brand)' }}>{fmtNum(availPts)}</div>
            <div className="muted" style={{ fontSize: 11.5 }}>Quy đổi ≈ {fmtMoney(Number(availPts) * 1000)}</div>
          </div>
          <div className="kpi">
            <span className="kpi-label">Điểm xét hạng kỳ hiện tại</span>
            <div className="kpi-val tnum">{fmtNum(rankPts)}</div>
            <div className="muted" style={{ fontSize: 11.5 }}>Hạng SD: {currentRank} · Hạng thực: {member.cardTypeInit || currentRank}</div>
          </div>
          <div className="kpi">
            <span className="kpi-label">Voucher &amp; Sắp hết hạn (30d)</span>
            <div className="kpi-val tnum">{vouchers.length} voucher</div>
            <div className="muted" style={{ fontSize: 11.5 }}>FIFO ≤ 30d: {fmtNum(fifoData?.expiring30DaysPoints ?? 0)} điểm</div>
          </div>
          <div className="kpi">
            <span className="kpi-label">Giao dịch RO &amp; Lượt dịch vụ</span>
            <div className="kpi-val tnum">{roRows.length} RO</div>
            <div className="muted" style={{ fontSize: 11.5 }}>{serviceTurns.length} lượt dịch vụ · {pointsRows.length} bút toán điểm</div>
          </div>
        </div>
      </div>

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'profile' ? 'active' : ''}`} onClick={() => switchTab('profile')}>
          1. Hồ sơ &amp; Thẻ ({rankHistory.length} kỳ xét hạng)
        </button>
        <button type="button" className={`tab-btn ${tab === 'points' ? 'active' : ''}`} onClick={() => switchTab('points')}>
          2. Lịch sử Điểm &amp; Voucher ({pointsRows.length} GD · {vouchers.length} VC)
        </button>
        <button type="button" className={`tab-btn ${tab === 'ro' ? 'active' : ''}`} onClick={() => switchTab('ro')}>
          3. Giao dịch RO ({roRows.length})
        </button>
      </div>

      {tab === 'profile' && (
        <>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))', gap: 14, marginBottom: 14 }}>
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <h2 className="card-title">Chỉnh sửa Hồ sơ Hội viên &amp; Phương tiện</h2>
                <button type="button" className="btn sm" onClick={saveMember}>Lưu cập nhật</button>
              </div>
              {editForm && (
                <div className="form-grid">
                  <div><label>Tên hội viên</label><input value={editForm.MemberName} onChange={e => setEditForm({ ...editForm, MemberName: e.target.value })} /></div>
                  <div><label>Số điện thoại</label><input value={editForm.PhoneNo} onChange={e => setEditForm({ ...editForm, PhoneNo: e.target.value })} /></div>
                  <div><label>CMT / CCCD</label><input value={editForm.IDCardNo} onChange={e => setEditForm({ ...editForm, IDCardNo: e.target.value })} /></div>
                  <div><label>Biển số xe</label><input value={editForm.CarNo} onChange={e => setEditForm({ ...editForm, CarNo: e.target.value })} /></div>
                  <div><label>Dòng xe</label><input value={editForm.ModelName} onChange={e => setEditForm({ ...editForm, ModelName: e.target.value })} /></div>
                  <div><label>Địa chỉ</label><input value={editForm.MemAddress} onChange={e => setEditForm({ ...editForm, MemAddress: e.target.value })} /></div>
                  <div style={{ gridColumn: '1 / -1' }}><label>Ghi chú</label><input value={editForm.Remark} onChange={e => setEditForm({ ...editForm, Remark: e.target.value })} /></div>
                </div>
              )}
            </div>

            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header"><h2 className="card-title">Thông tin Kỳ thẻ &amp; Chính sách Hạng ({policies.length})</h2></div>
              <div className="dl">
                <div className="dl-item"><span className="k">Số thẻ hiện hành</span><span className="v mono">{cardNo}</span></div>
                <div className="dl-item"><span className="k">Số khung (VIN)</span><span className="v mono">{member.vin || '—'}</span></div>
                <div className="dl-item"><span className="k">Đại lý đăng ký</span><span className="v mono">{member.dlCodeRegis} {member.mdcp_DLCPName ? `· ${member.mdcp_DLCPName}` : ''}</span></div>
                <div className="dl-item"><span className="k">Hiệu lực thẻ</span><span className="v mono">{fmtDate(cardDetail?.effDateStart)} → {fmtDate(cardDetail?.effDateEnd)}</span></div>
                <div className="dl-item"><span className="k">Số lượt DV trong kỳ</span><span className="v tnum">{cardDetail?.qtyVisitAvail ?? serviceTurns.length} lượt</span></div>
                <div className="dl-item"><span className="k">Trạng thái thẻ</span><span className="v"><StatusBadge value={cardDetail?.cardStatus || member.memberStatus} /></span></div>
              </div>
              {policies.length > 0 && (
                <div className="table-wrap">
                  <table data-no-row-detail="true">
                    <thead><tr><th>Hạng</th><th className="right">Điểm xét hạng</th><th className="right">Lượt DV tối thiểu</th><th className="right">% Tích điểm</th></tr></thead>
                    <tbody>
                      {policies.slice(0, 5).map((p, idx) => (
                        <tr key={idx}>
                          <td><RankBadge rank={p.cardType} /></td>
                          <td className="right tnum">{fmtNum(p.pointMin ?? p.pointCardRank ?? 0)}</td>
                          <td className="right tnum">{p.qtyVisitMin ?? 0}</td>
                          <td className="right tnum">{p.ratePoint ?? p.discountRate ?? '—'}%</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>

          <div className="card">
            <div className="card-header"><h2 className="card-title">Lịch sử Xét hạng Thẻ ({rankHistory.length})</h2></div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Mã kỳ xét</th><th>Loại xử lý</th><th>Hạng trước → Sau</th><th className="right">Điểm xét hạng</th><th>Ngày thực hiện</th><th>Người thực hiện</th></tr></thead>
                <tbody>
                  {rankHistory.map((r, i) => (
                    <tr key={i}>
                      <td className="mono"><b>{r.cardRankNo}</b></td>
                      <td><StatusBadge value={r.rankActionType || r.cardRankStatus} /></td>
                      <td><RankBadge rank={r.cardTypeUseBefore || 'I'} /> → <RankBadge rank={r.cardTypeUseAfter || currentRank} /></td>
                      <td className="right tnum">{fmtNum(r.pointCardRank)}</td>
                      <td className="mono">{fmtDateTime(r.createDTimeUTC)}</td>
                      <td className="mono">{r.createBy || '—'}</td>
                    </tr>
                  ))}
                  {rankHistory.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có lịch sử xét lên/giữ/hạ hạng.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}

      {tab === 'points' && (
        <>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(360px, 1fr))', gap: 14, marginBottom: 14 }}>
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header"><h2 className="card-title">Phát sinh nhanh Giao dịch Điểm</h2></div>
              <div className="form-grid">
                <div>
                  <label>Loại giao dịch</label>
                  <select value={txForm.DealPointType} onChange={e => setTxForm({ ...txForm, DealPointType: e.target.value })}>
                    <option value="POINTINCREASE">POINTINCREASE (Tích điểm DV)</option>
                    <option value="POINTUSE">POINTUSE (Tiêu điểm)</option>
                    <option value="PRPROGRAM">PRPROGRAM (Thưởng ưu đãi)</option>
                  </select>
                </div>
                <div><label>Số tiền (VNĐ)</label><input type="number" value={txForm.AmountChTotal} onChange={e => setTxForm({ ...txForm, AmountChTotal: e.target.value })} /></div>
                <div><label>Số điểm (0 = tự tính)</label><input type="number" value={txForm.PointRef} onChange={e => setTxForm({ ...txForm, PointRef: e.target.value })} /></div>
                <div><label>Diễn giải</label><input value={txForm.Remark} onChange={e => setTxForm({ ...txForm, Remark: e.target.value })} /></div>
              </div>
              <div style={{ marginTop: 10 }}>
                <button type="button" className="btn sm" onClick={submitQuickTx}>Ghi nhận giao dịch điểm</button>
              </div>
            </div>

            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header"><h2 className="card-title">Phát hành nhanh Voucher Hội viên</h2></div>
              <div className="form-grid">
                <div><label>Tên Voucher</label><input value={vcForm.VoucherName} onChange={e => setVcForm({ ...vcForm, VoucherName: e.target.value })} /></div>
                <div><label>Điểm cấp (Init)</label><input type="number" value={vcForm.PointVCInit} onChange={e => setVcForm({ ...vcForm, PointVCInit: e.target.value })} /></div>
                <div><label>Hạn mức dùng/lần</label><input type="number" value={vcForm.PointVCLimit} onChange={e => setVcForm({ ...vcForm, PointVCLimit: e.target.value })} /></div>
                <div><label>Hết hạn</label><input type="date" value={vcForm.EffDateEnd} onChange={e => setVcForm({ ...vcForm, EffDateEnd: e.target.value })} /></div>
              </div>
              <div style={{ marginTop: 10 }}>
                <button type="button" className="btn sm" onClick={issueQuickVoucher}>Phát hành E-Voucher</button>
              </div>
            </div>
          </div>

          <div className="card">
            <div className="card-header"><h2 className="card-title">Sổ cái Biến động Điểm ({pointsRows.length})</h2></div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Mã GD</th><th>Số thẻ</th><th>Loại GD</th><th className="right">Số tiền</th><th className="right">Điểm ±</th><th>Đại lý</th><th>Thời gian</th><th>Thao tác</th></tr></thead>
                <tbody>
                  {pointsRows.map((t, i) => (
                    <tr key={(t.refNo || i) + '_' + i}>
                      <td className="mono"><b>{t.refNo}</b></td>
                      <td className="mono">{t.cardNo}</td>
                      <td><StatusBadge value={t.dealPointType} /></td>
                      <td className="right tnum">{fmtMoney(t.amountChTotal)}</td>
                      <td className="right tnum" style={{ fontWeight: 700, color: (t.pointChTotal || 0) >= 0 ? 'var(--success)' : 'var(--danger)' }}>
                        {(t.pointChTotal || 0) >= 0 ? '+' : ''}{fmtNum(t.pointChTotal)}
                      </td>
                      <td className="mono">{t.dlCode}</td>
                      <td className="muted" style={{ fontSize: 11.5 }}>{t.createDTimeUTC}</td>
                      <td>
                        {t.isReversed !== '1' && !t.reversalOfAutoId ? (
                          <button type="button" className="btn warning xs" onClick={() => act(() => api.reverseTx({ autoId: t.autoId, reason: 'Đảo bút toán từ Hồ sơ 360' }), `Đã đảo bút toán #${t.autoId}!`)}>Đảo GD</button>
                        ) : <span className="pill">Đã đảo</span>}
                      </td>
                    </tr>
                  ))}
                  {pointsRows.length === 0 && <tr><td colSpan={8} className="center muted">Chưa phát sinh giao dịch điểm.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card">
            <div className="card-header"><h2 className="card-title">Kho E-Voucher Hội viên ({vouchers.length}) &amp; Ưu đãi đủ điều kiện ({promoEligible.length})</h2></div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Mã Voucher</th><th>Tên Voucher</th><th className="right">Điểm cấp</th><th className="right">Còn lại</th><th>Hiệu lực</th><th>Trạng thái</th></tr></thead>
                <tbody>
                  {vouchers.map((v, i) => (
                    <tr key={v.voucherNo || i}>
                      <td className="mono"><b>{v.voucherNo}</b></td>
                      <td>{v.voucherName || v.prmVoucherName || '—'}</td>
                      <td className="right tnum">{fmtNum(v.pointVCInit)}</td>
                      <td className="right tnum" style={{ fontWeight: 700, color: 'var(--brand)' }}>{fmtNum(v.pointVCRemain)}</td>
                      <td className="mono">{fmtDate(v.effDateStart)} → {fmtDate(v.effDateEnd)}</td>
                      <td><StatusBadge value={v.flagActive} /></td>
                    </tr>
                  ))}
                  {vouchers.length === 0 && <tr><td colSpan={6} className="center muted">Hội viên chưa có Voucher nào.</td></tr>}
                </tbody>
              </table>
            </div>
            {voucherTxs.length > 0 && (
              <>
                <div className="section-h">Lịch sử Sử dụng Voucher ({voucherTxs.length})</div>
                <div className="table-wrap">
                  <table data-no-row-detail="true">
                    <thead><tr><th>Mã Voucher</th><th>Tham chiếu RO</th><th className="right">Điểm đã dùng</th><th>Thời gian</th></tr></thead>
                    <tbody>
                      {voucherTxs.slice(0, 15).map((vt, idx) => (
                        <tr key={idx}>
                          <td className="mono">{vt.voucherNo}</td>
                          <td className="mono">{vt.refNo || vt.dealSerRONo || '—'}</td>
                          <td className="right tnum">{fmtNum(vt.pointVCUse ?? vt.pointChTotal)}</td>
                          <td className="muted">{vt.createDTimeUTC}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </div>
        </>
      )}

      {tab === 'ro' && (
        <>
          <div className="card">
            <div className="card-header">
              <h2 className="card-title">Lịch sử Quyết toán Dịch vụ RO của Hội viên ({roRows.length})</h2>
              <button
                type="button"
                className="btn sm"
                onClick={() => nav(`/ro-settlements/new?memberNo=${encodeURIComponent(member.memberNo)}&cardNo=${encodeURIComponent(cardDetail?.cardNo || member.cc_CardNo || '')}&dlCode=${encodeURIComponent(member.dlCodeRegis || 'DL001')}`)}
              >
                + Tạo &amp; Quyết toán RO mới
              </button>
            </div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Số RO</th><th>Đại lý</th><th>Số thẻ</th><th className="right">Tổng RO</th><th className="right">Điểm tích</th><th className="right">Chiết khấu</th><th>Trạng thái</th><th></th></tr></thead>
                <tbody>
                  {roRows.map(r => (
                    <tr key={r.dealSerRONo} className="clickable" data-no-row-detail="true" onClick={() => nav(`/ro-settlements/${encodeURIComponent(r.dealSerRONo)}`)}>
                      <td className="mono"><b>{r.dealSerRONo}</b></td>
                      <td className="mono">{r.dlCode}</td>
                      <td className="mono">{r.cardNo}</td>
                      <td className="right tnum">{fmtMoney(r.totalAmountRO)}</td>
                      <td className="right tnum" style={{ color: 'var(--success)', fontWeight: 700 }}>+{fmtNum(r.pointTotal)}</td>
                      <td className="right tnum">{fmtMoney(r.totalDiscount)}</td>
                      <td><StatusBadge value={r.dealSerROStatus} /></td>
                      <td className="right"><button type="button" className="btn ghost xs">Chi tiết ›</button></td>
                    </tr>
                  ))}
                  {roRows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 16 }}>Hội viên chưa phát sinh lệnh quyết toán RO nào.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card">
            <div className="card-header"><h2 className="card-title">Lượt dịch vụ xưởng 3S ({serviceTurns.length}) &amp; Chiết khấu dịch vụ ({discounts.length})</h2></div>
            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead><tr><th>Mã tham chiếu</th><th>Đại lý</th><th>Số thẻ</th><th className="right">Doanh thu RO</th><th className="right">Điểm tích</th><th>Thời gian</th></tr></thead>
                <tbody>
                  {serviceTurns.map((s, idx) => (
                    <tr key={idx}>
                      <td className="mono"><b>{s.refNo}</b></td>
                      <td className="mono">{s.dlCode}</td>
                      <td className="mono">{s.cardNo}</td>
                      <td className="right tnum">{fmtMoney(s.rO_TotalAmount)}</td>
                      <td className="right tnum" style={{ color: 'var(--success)', fontWeight: 700 }}>+{fmtNum(s.rO_PointTotal)}</td>
                      <td className="muted">{s.createDTimeUTC}</td>
                    </tr>
                  ))}
                  {serviceTurns.length === 0 && <tr><td colSpan={6} className="center muted">Chưa ghi nhận lượt dịch vụ.</td></tr>}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}
    </>
  )
}

/* ============================================================================
   4. /promotions/:code — Chi tiết Chương trình Ưu đãi / Voucher Xe mới toàn trang
   ============================================================================ */
export function PromotionDetailPage() {
  const { code } = useParams()
  const nav = useNavigate()
  const decoded = decodeURIComponent(code || '').trim()

  const [kind, setKind] = useState('') // 'promo' | 'voucherNew' | 'carNew'
  const [data, setData] = useState(null)
  const [editHdr, setEditHdr] = useState(null)
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)

  const load = useCallback(async () => {
    setLoading(true)
    setMsg(null)
    try {
      const prRes = await api.promoGet({ KeyWord: decoded }).catch(() => null)
      const hitPromo = (prRes?.lst_Mst_PromotionProgram || []).find(
        x => String(x.prProgramCode || '').toLowerCase() === decoded.toLowerCase()
      )
      if (hitPromo) {
        setKind('promo')
        const pDtls = (prRes.lst_Mst_PromotionProgramDtl || []).filter(d => d.prProgramCode === hitPromo.prProgramCode)
        const pSpecs = (prRes.lst_Mst_PromotionProgramSpec || []).filter(s => s.prProgramCode === hitPromo.prProgramCode)
        setData({ p: hitPromo, pDtls, pSpecs })
        setEditHdr({
          PrProgramCode: hitPromo.prProgramCode,
          PrProgramName: hitPromo.prProgramName || '',
          EffDateStart: fmtDate(hitPromo.effDateStart) !== '—' ? fmtDate(hitPromo.effDateStart) : todayIso(),
          EffDateEnd: fmtDate(hitPromo.effDateEnd) !== '—' ? fmtDate(hitPromo.effDateEnd) : '2027-12-31',
          FlagAllDL: hitPromo.flagAllDL || '1',
          FlagActive: hitPromo.flagActive || '1',
          Remark: hitPromo.remark || ''
        })
        return
      }

      const vncRes = await api.prmVoucherNewCarByCode(decoded).catch(() => null)
      if (vncRes?.data?.prm_VoucherNewCar) {
        setKind('voucherNew')
        setData(vncRes.data)
        return
      }

      const cnRes = await api.prmCarNewByCode(decoded).catch(() => null)
      if (cnRes?.data?.prm_CarNew) {
        setKind('carNew')
        setData(cnRes.data)
        return
      }

      setData(null)
    } finally {
      setLoading(false)
    }
  }, [decoded])

  useEffect(() => { load() }, [load])

  useVinaPageExport(
    data
      ? {
          label: `Chương trình ${decoded}`,
          onExcel: () => {
            const rows = kind === 'promo'
              ? (data.pDtls || [])
              : kind === 'voucherNew'
                ? (data.lst_Prm_VoucherNewCarDtl || [])
                : (data.lst_Prm_CarNewDtl || [])
            return api.exportTableXlsx({
              title: `CHI TIẾT CHƯƠNG TRÌNH ƯU ĐÃI ${decoded}`,
              sheetName: 'PromoDetail',
              fileName: `uu-dai-${decoded}.xlsx`,
              columns: kind === 'promo'
                ? [
                    { header: 'Hạng thẻ', key: 'cardType', width: 14 },
                    { header: 'Số lượng', key: 'qty', width: 14, align: 'right' },
                    { header: 'ĐVT', key: 'unit', width: 14 },
                    { header: 'Trạng thái', key: 'flagActive', width: 14 }
                  ]
                : [
                    { header: 'STT', key: 'idx', width: 10 },
                    { header: 'Điểm tặng', key: kind === 'voucherNew' ? 'pointVoucher' : 'pointVal', width: 16, align: 'right' },
                    { header: 'Mô tả', key: 'remark', width: 32 }
                  ],
              rows
            })
          },
          onPdf: () => api.exportLoyaltyPdf()
        }
      : null,
    [data, kind, decoded]
  )

  const act = async (fn, okText) => {
    try {
      await fn()
      setMsg({ ok: true, text: okText })
      await load()
    } catch (e) { setMsg({ ok: false, text: e.message }) }
  }

  if (loading && !data) return <div className="card muted">Đang tải chi tiết chương trình ưu đãi {decoded}…</div>
  if (!data) {
    return (
      <div className="card">
        <Flash msg={{ ok: false, text: `Không tìm thấy chương trình ưu đãi "${decoded}".` }} />
        <button type="button" className="btn sm" onClick={() => nav('/promotions')}>← Quay lại Chương trình Ưu đãi</button>
      </div>
    )
  }

  if (kind === 'promo') {
    const { p, pDtls, pSpecs } = data
    return (
      <>
        <PageHeader
          backTo="/promotions?tab=promo"
          backLabel="Danh sách Chương trình Ưu đãi"
          title={`${p.prProgramCode} — ${p.prProgramName}`}
          subtitle={`Hiệu lực: ${fmtDate(p.effDateStart)} → ${fmtDate(p.effDateEnd)} · Phạm vi: ${p.flagAllDL === '1' ? 'Toàn bộ Đại lý 3S' : `${pSpecs.length} Đại lý chỉ định`}`}
          badges={<StatusBadge value={p.flagActive} />}
          actions={
            <button
              type="button"
              className="btn sm"
              onClick={() => act(() => api.promoUpdate({
                Mst_PromotionProgram: editHdr,
                Lst_Mst_PromotionProgramDtl: pDtls.map(d => ({ CardType: d.cardType, Qty: Number(d.qty) || 0, Unit: d.unit || 'Lần' })),
                Lst_Mst_PromotionProgramSpec: editHdr.FlagAllDL === '1' ? [] : pSpecs.map(s => ({ DLCode: s.dlCode }))
              }), `Đã lưu cấu hình chương trình ${p.prProgramCode}!`)}
            >
              Lưu thay đổi
            </button>
          }
        />

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {editHdr && (
          <div className="card">
            <div className="card-header"><h2 className="card-title">Cấu hình chung Chương trình Ưu đãi</h2></div>
            <div className="form-grid">
              <div><label>Mã chương trình</label><input disabled value={editHdr.PrProgramCode} /></div>
              <div><label>Tên chương trình</label><input value={editHdr.PrProgramName} onChange={e => setEditHdr({ ...editHdr, PrProgramName: e.target.value })} /></div>
              <div><label>Hiệu lực từ</label><input type="date" value={editHdr.EffDateStart} onChange={e => setEditHdr({ ...editHdr, EffDateStart: e.target.value })} /></div>
              <div><label>Hiệu lực đến</label><input type="date" value={editHdr.EffDateEnd} onChange={e => setEditHdr({ ...editHdr, EffDateEnd: e.target.value })} /></div>
              <div>
                <label>Trạng thái hiệu lực</label>
                <select value={editHdr.FlagActive} onChange={e => setEditHdr({ ...editHdr, FlagActive: e.target.value })}>
                  <option value="1">Đang hoạt động</option>
                  <option value="0">Ngưng áp dụng</option>
                </select>
              </div>
              <div><label>Ghi chú</label><input value={editHdr.Remark} onChange={e => setEditHdr({ ...editHdr, Remark: e.target.value })} /></div>
            </div>
          </div>
        )}

        <div className="card">
          <div className="card-header"><h2 className="card-title">Định mức Ưu đãi theo Hạng thẻ ({pDtls.length})</h2></div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>Hạng thẻ</th><th className="right">Số lượng định mức</th><th>Đơn vị tính</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {pDtls.map((d, i) => (
                  <tr key={i}>
                    <td><RankBadge rank={d.cardType} /></td>
                    <td className="right tnum"><b>{d.qty}</b></td>
                    <td>{d.unit}</td>
                    <td><StatusBadge value={d.flagActive} /></td>
                  </tr>
                ))}
                {pDtls.length === 0 && <tr><td colSpan={4} className="center muted">Chưa khai báo định mức theo hạng thẻ.</td></tr>}
              </tbody>
            </table>
          </div>
          {p.flagAllDL !== '1' && (
            <>
              <div className="section-h">Danh sách Đại lý 3S áp dụng ({pSpecs.length})</div>
              <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>
                {pSpecs.map((s, i) => <span key={i} className="pill">{s.dlCode}</span>)}
              </div>
            </>
          )}
        </div>
      </>
    )
  }

  if (kind === 'voucherNew') {
    const hdr = data.prm_VoucherNewCar
    const dtl = data.lst_Prm_VoucherNewCarDtl || []
    const specs = data.lst_Prm_VoucherNewCarSpec || []
    return (
      <>
        <PageHeader
          backTo="/promotions?tab=voucherNew"
          backLabel="CT Tặng Voucher Xe mới"
          title={`${hdr.prmVoucherCode} — ${hdr.prmVoucherName}`}
          subtitle={`Hiệu lực: ${fmtDate(hdr.effDateStart)} → ${hdr.effDateEnd ? fmtDate(hdr.effDateEnd) : '∞'} · Hạn Voucher: ${hdr.validityPeriod} tháng`}
          badges={<StatusBadge value={hdr.prmVoucherStatus} />}
          actions={
            <>
              {hdr.prmVoucherStatus === 'PENDING' && <button type="button" className="btn info sm" onClick={() => act(() => api.prmVoucherNewCarApprove({ PrmVoucherCode: hdr.prmVoucherCode }), 'Đã duyệt CT Voucher xe mới!')}>Duyệt chương trình</button>}
              {hdr.prmVoucherStatus === 'APPROVE' && <button type="button" className="btn success sm" onClick={() => act(() => api.prmVoucherNewCarFinish({ PrmVoucherCode: hdr.prmVoucherCode }), 'Đã hoàn tất hiệu lực!')}>Hoàn tất</button>}
              {(hdr.prmVoucherStatus === 'PENDING' || hdr.prmVoucherStatus === 'APPROVE') && <button type="button" className="btn gray sm" onClick={() => act(() => api.prmVoucherNewCarCancel({ PrmVoucherCode: hdr.prmVoucherCode }), 'Đã hủy chương trình!')}>Hủy CT</button>}
            </>
          }
        />
        <Flash msg={msg} onClose={() => setMsg(null)} />
        <div className="card">
          <WorkflowStepper steps={PRM_STEPS} currentIdx={prmStepIndex(hdr.prmVoucherStatus)} />
          <div className="dl">
            <div className="dl-item"><span className="k">Giới hạn từ ngày giao xe</span><span className="v">{hdr.qtyDayLimitFDlvDate} ngày</span></div>
            <div className="dl-item"><span className="k">Thời hạn Voucher</span><span className="v">{hdr.validityPeriod} tháng</span></div>
            <div className="dl-item"><span className="k">Phạm vi Model</span><span className="v">{hdr.flagAllModel === '1' ? 'Tất cả Model' : 'Theo dòng xe chỉ định'}</span></div>
            <div className="dl-item"><span className="k">Điểm tặng chung</span><span className="v tnum">{fmtNum(hdr.pointVoucherAllModel)} điểm</span></div>
          </div>
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead><tr><th>STT</th><th>Model áp dụng</th><th className="right">Điểm tặng xe mới</th><th className="right">Dùng tối đa/lần DV</th><th>Mô tả</th></tr></thead>
              <tbody>
                {dtl.map((d, i) => {
                  const spec = specs.find(s => s.idx === d.idx)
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
                {dtl.length === 0 && <tr><td colSpan={5} className="center muted">Áp dụng chung toàn bộ Model: {fmtNum(hdr.pointVoucherAllModel)} điểm.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      </>
    )
  }

  const hdr = data.prm_CarNew
  const dtl = data.lst_Prm_CarNewDtl || []
  const specs = data.lst_Prm_CarNewSpec || []
  return (
    <>
      <PageHeader
        backTo="/promotions?tab=carNew"
        backLabel="CT Tặng Điểm Xe mới"
        title={`${hdr.prmcnCode || hdr.prmcnCodeSys} — ${hdr.prmcnName}`}
        subtitle={`Đại lý: ${hdr.dlcpCode || 'Tất cả'} · Hiệu lực: ${fmtDate(hdr.effDateStart)} → ${hdr.effDateEnd ? fmtDate(hdr.effDateEnd) : '∞'}`}
        badges={<StatusBadge value={hdr.prmcnStatus} />}
        actions={
          <>
            {hdr.prmcnStatus === 'PENDING' && <button type="button" className="btn info sm" onClick={() => act(() => api.prmCarNewApprove({ PRMCNCodeSys: hdr.prmcnCodeSys }), 'Đã duyệt CT tặng điểm xe mới!')}>Duyệt</button>}
            {hdr.prmcnStatus === 'APPROVE' && <button type="button" className="btn success sm" onClick={() => act(() => api.prmCarNewFinish({ PRMCNCodeSys: hdr.prmcnCodeSys }), 'Đã hoàn tất hiệu lực!')}>Hoàn tất</button>}
            {(hdr.prmcnStatus === 'PENDING' || hdr.prmcnStatus === 'APPROVE') && <button type="button" className="btn gray sm" onClick={() => act(() => api.prmCarNewCancel({ PRMCNCodeSys: hdr.prmcnCodeSys }), 'Đã hủy chương trình!')}>Hủy CT</button>}
          </>
        }
      />
      <Flash msg={msg} onClose={() => setMsg(null)} />
      <div className="card">
        <WorkflowStepper steps={PRM_STEPS} currentIdx={prmStepIndex(hdr.prmcnStatus)} />
        <div className="table-wrap">
          <table data-no-row-detail="true">
            <thead><tr><th>STT</th><th>Model áp dụng</th><th className="right">Điểm thưởng</th><th>Mô tả</th></tr></thead>
            <tbody>
              {dtl.map((d, i) => {
                const spec = specs.find(s => s.idx === d.idx)
                return (
                  <tr key={i}>
                    <td>{d.idx}</td>
                    <td className="mono">{spec?.modelCode || 'Tất cả Model'}</td>
                    <td className="right tnum"><b>{fmtNum(d.pointVal)}</b></td>
                    <td>{d.remark || '—'}</td>
                  </tr>
                )
              })}
              {dtl.length === 0 && <tr><td colSpan={4} className="center muted">Áp dụng chung toàn bộ Model: {fmtNum(hdr.pointValAllModel)} điểm.</td></tr>}
            </tbody>
          </table>
        </div>
      </div>
    </>
  )
}
