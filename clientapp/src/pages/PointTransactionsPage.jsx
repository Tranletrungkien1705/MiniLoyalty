import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney, fmtNum, todayIso } from '../api'
import { CollapsibleFilterBar, DetailDrawer } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

export default function PointTransactionsPage() {
  const [sp] = useSearchParams()
  const initTab = sp.get('tab') || 'tx'
  const [tab, setTab] = useState(['tx', 'ro', 'fifo', 'batch'].includes(initTab) ? initTab : 'tx')
  const [msg, setMsg] = useState(null)
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  useEffect(() => {
    const t = sp.get('tab')
    if (t && ['tx', 'ro', 'fifo', 'batch'].includes(t)) setTab(t)
  }, [sp])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Giao dịch Điểm, FIFO &amp; Quyết toán Dịch vụ RO</h1>
            <div className="muted">Tích/Tiêu điểm (1 điểm = 1.000₫) · Hết hạn FIFO &amp; Đảo bút toán · Quyết toán RO đa dòng &amp; Duyệt hủy 4 mắt</div>
          </div>
        </div>

        <div className="tabs">
          <button type="button" id="tab-tx" className={`tab-btn ${tab === 'tx' ? 'active' : ''}`} onClick={() => setTab('tx')}>Sổ cái Điểm</button>
          <button type="button" id="tab-ro" className={`tab-btn ${tab === 'ro' ? 'active' : ''}`} onClick={() => setTab('ro')}>Quyết toán RO &amp; Hủy 4 mắt</button>
          <button type="button" id="tab-fifo" className={`tab-btn ${tab === 'fifo' ? 'active' : ''}`} onClick={() => setTab('fifo')}>Hết hạn FIFO &amp; Lô điểm</button>
          <button type="button" id="tab-batch" className={`tab-btn ${tab === 'batch' ? 'active' : ''}`} onClick={() => setTab('batch')}>Tích điểm Mua xe &amp; Sinh nhật</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'tx' && <CardTransactionsTab flash={flash} />}
        {tab === 'ro' && <DealSerRoTab flash={flash} />}
        {tab === 'fifo' && <FifoExpiryTab flash={flash} />}
        {tab === 'batch' && <BatchPointTab flash={flash} />}
      </div>
    </div>
  )
}

function CardTransactionsTab({ flash }) {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ CardNo: '', MemberNo: '', DealPointType: '', DLCode: '', Ft_PageIndex: 0, Ft_PageSize: 15 })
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
  useEffect(() => { load(filter) }, [filter.Ft_PageIndex, filter.Ft_PageSize])

  useVinaPageExport({
    label: 'Sổ cái Giao dịch Điểm',
    onExcel: () => api.exportTableXlsx({
      title: 'SỔ CÁI GIAO DỊCH ĐIỂM HỘI VIÊN',
      sheetName: 'SoCaiDiem',
      fileName: 'so-cai-giao-dich-diem.xlsx',
      columns: [
        { header: 'Mã GD', key: 'refNo', width: 18 },
        { header: 'Số thẻ', key: 'cardNo', width: 16 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Tên HV', key: 'cm_MemberName', width: 22 },
        { header: 'Hạng', key: 'cardTypeUse', width: 10 },
        { header: 'Loại GD', key: 'dealPointType', width: 16 },
        { header: 'Số tiền', key: 'amountChTotal', width: 15, align: 'right' },
        { header: 'Điểm biến động', key: 'pointChTotal', width: 14, align: 'right' },
        { header: 'Đại lý', key: 'dlCode', width: 12 },
        { header: 'Thời gian UTC', key: 'createDTimeUTC', width: 18 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'SỔ CÁI GIAO DỊCH ĐIỂM HỘI VIÊN',
      subtitle: `${rows.length} giao dịch hiển thị (Tổng ${total})`,
      fileName: 'so-cai-giao-dich-diem.pdf',
      columns: [
        { header: 'Mã GD', key: 'refNo', width: 16 },
        { header: 'Số thẻ', key: 'cardNo', width: 15 },
        { header: 'Hội viên', key: 'cm_MemberName', width: 20 },
        { header: 'Loại GD', key: 'dealPointType', width: 14 },
        { header: 'Số tiền', key: 'amountChTotal', width: 14, align: 'right' },
        { header: 'Điểm ±', key: 'pointChTotal', width: 12, align: 'right' },
        { header: 'Đại lý', key: 'dlCode', width: 10 }
      ],
      rows
    })
  }, [rows, total])

  const doReverse = async (t) => {
    try {
      const r = await api.reverseTx({ autoId: t.autoId, reason: 'Đảo bút toán từ Sổ cái điểm' })
      flash(true, `Đã đảo bút toán #${t.autoId} (RevId=${r.reversalAutoId}) · Số dư mới: ${fmtNum(r.memberPointAvail)}đ`)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <>
      <CollapsibleFilterBar
        title="Điều kiện tra cứu sổ cái điểm"
        activeCount={Object.entries(filter).filter(([k, v]) => !k.startsWith('Ft_') && v !== '').length}
        onSearch={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); load(nf, false) }}
        onReset={() => { const nf = { CardNo: '', MemberNo: '', DealPointType: '', DLCode: '', Ft_PageIndex: 0, Ft_PageSize: 15 }; setFilter(nf); load(nf, false) }}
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
              <th>Mã GD</th><th>Số thẻ</th><th>Hội viên</th><th>Hạng</th><th>Loại GD</th>
              <th className="right">Số tiền</th><th className="right">Điểm biến động</th><th>Đại lý</th><th>Thời gian UTC</th><th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chưa có giao dịch.</td></tr>}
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
                <td onClick={e => e.stopPropagation()}>
                  {t.isReversed !== '1' && !t.reversalOfAutoId ? (
                    <button type="button" className="btn warning xs" onClick={() => doReverse(t)}>Đảo GD</button>
                  ) : (
                    <span className="pill">Đã đảo</span>
                  )}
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
            label="Số thẻ"
            type="card"
            required
            value={f.CardNo}
            onChange={v => setF({ ...f, CardNo: v })}
          />
          <div>
            <label>Loại giao dịch *</label>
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
          <PickerField label="Đại lý thực hiện" type="dealer" value={f.DLCode} onChange={v => setF({ ...f, DLCode: v })} />
          <PickerField label="Mã CT Ưu đãi (nếu có)" type="promotion" value={f.PrProgramCode} onChange={v => setF({ ...f, PrProgramCode: v })} />
          <div><label>Mã tham chiếu</label><input value={f.TransactionNo} onChange={e => setF({ ...f, TransactionNo: e.target.value })} placeholder="Tự sinh nếu trống" /></div>
          <div><label>Diễn giải</label><input id="tx-remark" value={f.Remark} onChange={e => setF({ ...f, Remark: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}

function DealSerRoTab({ flash }) {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [voidReqs, setVoidReqs] = useState([])
  const [summary, setSummary] = useState(null)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [showForm, setShowForm] = useState(false)
  const [detail, setDetail] = useState(null)

  const currentUserCode = useMemo(() => {
    try { return JSON.parse(localStorage.getItem('ml_user') || '{}')?.userCode || 'admin@htv.vn' }
    catch { return 'admin@htv.vn' }
  }, [])

  const load = async () => {
    try {
      const [r, v] = await Promise.all([api.dealSerRoSearch({}), api.roVoidRequests({ page: 1, pageSize: 50 })])
      setRows(r.data?.lst_Crd_DealSerRO || [])
      setSummary(r.data?.mySummaryTable || null)
      setVoidReqs(v.items || [])
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load() }, [])

  const openDetail = async (no) => {
    try {
      const r = await api.dealSerRoDetail(no)
      setDetail(r.data)
    } catch (e) { flash(false, e.message) }
  }

  const requestVoid = async (roNo) => {
    try {
      await api.roVoidRequest({ dealSerRONo: roNo, reasonCode: 'ERR_BILLING', remark: `Đề xuất hủy RO ${roNo}`, makerUserCode: currentUserCode })
      flash(true, `Đã gửi yêu cầu hủy RO ${roNo} vào hàng đợi Checker 4 mắt!`)
      load()
    } catch (e) { flash(false, e.message) }
  }

  const handleVoidApproval = async (adj, approve) => {
    try {
      if (approve) {
        await api.roVoidApprove({ adjId: adj.adjId, checkerUserCode: currentUserCode, remark: 'Duyệt hủy RO' })
        flash(true, `Đã duyệt hủy RO ${adj.refNo} & hoàn tác sổ cái điểm/voucher!`)
      } else {
        await api.roVoidReject({ adjId: adj.adjId, checkerUserCode: currentUserCode, remark: 'Từ chối hủy RO' })
        flash(true, `Đã từ chối phiếu hủy ${adj.adjCode}.`)
      }
      load()
    } catch (e) { flash(false, e.message) }
  }

  const pagedRows = useMemo(() => rows.slice((page - 1) * pageSize, page * pageSize), [rows, page, pageSize])

  useVinaPageExport({
    label: 'Quyết toán Dịch vụ RO & Hủy 4 mắt',
    onExcel: () => api.exportTableXlsx({
      title: 'QUYẾT TOÁN DỊCH VỤ RO',
      sheetName: 'DealSerRO',
      fileName: 'quyet-toan-ro.xlsx',
      columns: [
        { header: 'Số RO', key: 'dealSerRONo', width: 18 },
        { header: 'Đại lý', key: 'dlCode', width: 12 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Số thẻ', key: 'cardNo', width: 16 },
        { header: 'Tổng RO', key: 'totalAmountRO', width: 16, align: 'right' },
        { header: 'Điểm tích', key: 'pointTotal', width: 14, align: 'right' },
        { header: 'Chiết khấu', key: 'totalDiscount', width: 16, align: 'right' },
        { header: 'Trạng thái', key: 'dealSerROStatus', width: 14 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'QUYẾT TOÁN DỊCH VỤ RO',
      subtitle: `Tổng cộng ${rows.length} phiếu RO`,
      fileName: 'quyet-toan-ro.pdf',
      columns: [
        { header: 'Số RO', key: 'dealSerRONo', width: 16 },
        { header: 'ĐL', key: 'dlCode', width: 10 },
        { header: 'Mã HV', key: 'memberNo', width: 13 },
        { header: 'Tổng RO', key: 'totalAmountRO', width: 15, align: 'right' },
        { header: 'Điểm tích', key: 'pointTotal', width: 12, align: 'right' },
        { header: 'Trạng thái', key: 'dealSerROStatus', width: 12 }
      ],
      rows
    })
  }, [rows])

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
        <button type="button" className="btn sm" onClick={() => nav('/ro-settlements/new')}>+ Tạo &amp; Quyết toán RO đa dòng</button>
      </div>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead>
            <tr>
              <th>Số RO</th><th>Đại lý</th><th>Hội viên</th><th>Số thẻ</th><th>Hạng DK</th>
              <th className="right">Tổng RO</th><th className="right">Điểm tích</th><th className="right">Chiết khấu</th><th>Trạng thái</th><th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {pagedRows.map(r => (
              <tr key={r.dealSerRONo} className="clickable" data-no-row-detail="true" onClick={() => nav(`/ro-settlements/${encodeURIComponent(r.dealSerRONo)}`)}>
                <td className="mono"><b>{r.dealSerRONo}</b></td>
                <td className="mono">{r.dlCode}</td>
                <td className="mono">{r.memberNo}</td>
                <td className="mono">{r.cardNo}</td>
                <td><RankBadge rank={r.cardTypeExpect || r.cardTypeUse} /></td>
                <td className="right">{fmtMoney(r.totalAmountRO)}</td>
                <td className="right" style={{ color: 'var(--success)', fontWeight: 700 }}>+{fmtNum(r.pointTotal)}</td>
                <td className="right">{fmtMoney(r.totalDiscount)}</td>
                <td><StatusBadge value={r.dealSerROStatus} /></td>
                <td onClick={e => e.stopPropagation()}>
                  <div className="row" style={{ gap: 4 }}>
                    <button type="button" className="btn ghost xs" onClick={() => nav(`/ro-settlements/${encodeURIComponent(r.dealSerRONo)}`)}>Chi tiết ›</button>
                    {r.dealSerROStatus !== 'VOIDED' && (
                      <button type="button" className="btn warning xs" onClick={() => requestVoid(r.dealSerRONo)}>Đề xuất hủy</button>
                    )}
                  </div>
                </td>
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chưa có phiếu RO.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={rows.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />

      <div className="section-h"><span>Hàng đợi Duyệt Hủy RO — Kiểm soát 4 mắt (Maker != Checker: {voidReqs.length})</span></div>
      <div className="table-wrap" style={{ marginBottom: 12 }}>
        <table>
          <thead><tr><th>Mã phiếu</th><th>Số RO</th><th>Hội viên</th><th>Lý do</th><th>Maker</th><th>Checker</th><th>Trạng thái</th><th>Thao tác duyệt</th></tr></thead>
          <tbody>
            {voidReqs.map(v => (
              <tr key={v.adjId}>
                <td className="mono"><b>{v.adjCode}</b></td>
                <td className="mono">{v.refNo}</td>
                <td className="mono">{v.memberNo}</td>
                <td>{v.reasonCode} · {v.remark}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{v.makerUserCode}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{v.checkerUserCode || '—'}</td>
                <td><StatusBadge value={v.status} /></td>
                <td>
                  {v.status === 'PENDING' && (
                    <div className="row" style={{ gap: 4 }}>
                      <button type="button" className="btn success xs" onClick={() => handleVoidApproval(v, true)}>Duyệt hủy RO</button>
                      <button type="button" className="btn danger xs" onClick={() => handleVoidApproval(v, false)}>Từ chối</button>
                    </div>
                  )}
                </td>
              </tr>
            ))}
            {voidReqs.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 14 }}>Chưa có yêu cầu hủy RO.</td></tr>}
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
    IdempotencyKey: `IDEM-${Date.now()}-${Math.random().toString(36).slice(2, 7).toUpperCase()}`,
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
            label="Hội viên"
            type="activeMember"
            required
            value={form.MemberNo}
            onChange={v => setForm({ ...form, MemberNo: v })}
            onPickRow={row => setForm(p => ({ ...p, MemberNo: getPropCI(row, 'memberNo') || p.MemberNo, CardNo: getPropCI(row, 'cc_CardNo') || p.CardNo }))}
          />
          <PickerField label="Số thẻ" type="card" value={form.CardNo} onChange={v => setForm({ ...form, CardNo: v })} />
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
          <span>Chi tiết Đối tượng Thanh toán</span>
          <button type="button" className="btn ghost xs" onClick={() => setDtls(p => [...p, { ExpenseType: '', Amount: 0 }])}>+ Thêm dòng TT</button>
        </div>
        <div className="table-wrap" style={{ marginBottom: 12 }}>
          <table>
            <thead><tr><th>Đối tượng TT *</th><th>Giá trị sửa chữa (VNĐ)</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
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
          <span>Voucher áp dụng</span>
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

function FifoExpiryTab({ flash }) {
  const [data, setData] = useState(null)
  const [memberNo, setMemberNo] = useState('')
  const [cutoffDate, setCutoffDate] = useState(() => todayIso())
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [running, setRunning] = useState(false)

  const load = async (mn = memberNo) => {
    try {
      const r = await api.fifoSummary({ memberNo: mn || undefined })
      setData(r)
    } catch (e) { flash(false, e.message) }
  }
  useEffect(() => { load('') }, [])

  const runExpiry = async () => {
    setRunning(true)
    try {
      const r = await api.runFifoExpiry({ cutoffDate, memberNo: memberNo || undefined })
      flash(true, `FIFO Engine hoàn tất: phân bổ ${r.allocatedPairs} cặp (${fmtNum(r.totalAllocatedPoints)}đ) · Chốt hết hạn ${r.expiredBatchCount} lô (${fmtNum(r.totalExpiredPoints)}đ)!`)
      load(memberNo)
    } catch (e) { flash(false, e.message) }
    finally { setRunning(false) }
  }

  const batches = data?.batches || []
  const paged = useMemo(() => batches.slice((page - 1) * pageSize, page * pageSize), [batches, page, pageSize])

  useVinaPageExport({
    label: 'Hết hạn FIFO & Lô điểm',
    onExcel: () => api.exportTableXlsx({
      title: 'BÁO CÁO LÔ ĐIỂM FIFO & TUỔI THỌ ĐIỂM',
      sheetName: 'FifoBatches',
      fileName: 'fifo-lo-diem.xlsx',
      columns: [
        { header: 'AutoId', key: 'autoId', width: 10 },
        { header: 'Mã GD', key: 'refNo', width: 18 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Loại GD', key: 'dealPointType', width: 16 },
        { header: 'Điểm đầu', key: 'pointInit', width: 12, align: 'right' },
        { header: 'Đã tiêu', key: 'pointAllocated', width: 12, align: 'right' },
        { header: 'Hết hạn', key: 'pointExpired', width: 12, align: 'right' },
        { header: 'Còn dư', key: 'pointRemain', width: 12, align: 'right' },
        { header: 'Ngày hết hạn', key: 'pointExpiryDTime', width: 16 },
        { header: 'Nhóm tuổi', key: 'agingBucket', width: 12 }
      ],
      rows: batches
    }),
    onPdf: () => api.exportTablePdf({
      title: 'BÁO CÁO LÔ ĐIỂM FIFO & TUỔI THỌ ĐIỂM',
      subtitle: `${batches.length} lô điểm · Còn dư ${fmtNum(data?.totalRemainPoints ?? 0)} điểm`,
      fileName: 'fifo-lo-diem.pdf',
      columns: [
        { header: 'Mã GD', key: 'refNo', width: 16 },
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Loại', key: 'dealPointType', width: 14 },
        { header: 'Đầu kỳ', key: 'pointInit', width: 12, align: 'right' },
        { header: 'Còn dư', key: 'pointRemain', width: 12, align: 'right' },
        { header: 'Hết hạn', key: 'pointExpiryDTime', width: 15 },
        { header: 'Tuổi', key: 'agingBucket', width: 11 }
      ],
      rows: batches
    })
  }, [batches, data?.totalRemainPoints])

  return (
    <div>
      <div className="kpi-grid" style={{ marginBottom: 14 }}>
        <div className="kpi"><span className="kpi-label">Tổng điểm lô FIFO còn dư</span><div className="kpi-val">{fmtNum(data?.totalRemainPoints ?? 0)}</div></div>
        <div className="kpi"><span className="kpi-label">Sắp hết hạn ≤ 30 ngày</span><div className="kpi-val" style={{ color: 'var(--warn)' }}>{fmtNum(data?.expiring30DaysPoints ?? 0)}</div></div>
        <div className="kpi"><span className="kpi-label">Quá hạn chờ chốt trừ</span><div className="kpi-val" style={{ color: 'var(--err)' }}>{fmtNum(data?.expiredPendingPoints ?? 0)}</div></div>
      </div>

      <div className="filter-bar">
        <div className="f-item"><PickerField label="Lọc Hội viên" type="member" value={memberNo} onChange={setMemberNo} /></div>
        <div className="f-item" style={{ maxWidth: 190 }}><label>Ngày chốt hết hạn (Cutoff)</label><input type="date" value={cutoffDate} onChange={e => setCutoffDate(e.target.value)} /></div>
        <button type="button" className="btn ghost sm" onClick={() => { setPage(1); load(memberNo) }}>Tải lô FIFO</button>
        <button type="button" id="btn-run-fifo" className="btn sm" disabled={running} onClick={runExpiry}>
          {running ? 'Đang xử lý FIFO...' : 'Chạy Engine Hết hạn FIFO'}
        </button>
      </div>

      <div className="table-wrap">
        <table>
          <thead><tr><th>Lô #</th><th>Mã GD</th><th>Hội viên</th><th>Loại</th><th className="right">Đầu kỳ</th><th className="right">Đã tiêu (FIFO)</th><th className="right">Đã hết hạn</th><th className="right">Còn dư</th><th>Ngày hết hạn</th><th>Nhóm tuổi</th></tr></thead>
          <tbody>
            {paged.map(b => (
              <tr key={b.autoId}>
                <td className="mono">{b.autoId}</td>
                <td className="mono"><b>{b.refNo}</b></td>
                <td><span className="mono">{b.memberNo}</span> · {b.memberName}</td>
                <td><StatusBadge value={b.dealPointType} /></td>
                <td className="right tnum">{fmtNum(b.pointInit)}</td>
                <td className="right tnum">{fmtNum(b.pointAllocated)}</td>
                <td className="right tnum">{fmtNum(b.pointExpired)}</td>
                <td className="right tnum" style={{ fontWeight: 700 }}>{fmtNum(b.pointRemain)}</td>
                <td className="mono">{b.pointExpiryDTime || 'Không hết hạn'}</td>
                <td><span className={`badge ${b.agingBucket === 'EXPIRED' ? 'danger' : b.agingBucket === '0-30d' ? 'warning' : 'success'}`}>{b.agingBucket}</span></td>
              </tr>
            ))}
            {batches.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 18 }}>Chưa có lô điểm FIFO.</td></tr>}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={batches.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
    </div>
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

  const batchSummaryRows = [
    { batchType: 'Tích điểm Mua xe mới', count: addCands.length, status: 'Sẵn sàng quét' },
    { batchType: 'Chính sách Tặng điểm Sinh nhật', count: bdayCands.length, status: 'Đang hiệu lực' },
  ]
  const batchExportRows = addCands.length > 0 ? addCands : batchSummaryRows

  useVinaPageExport({
    label: 'Tích điểm Mua xe & Sinh nhật',
    onExcel: () => api.exportTableXlsx({
      title: 'DANH SÁCH QUÉT TÍCH ĐIỂM MUA XE & SINH NHẬT',
      sheetName: 'QuetDiem',
      fileName: 'tich-diem-mua-xe-sinh-nhat.xlsx',
      columns: addCands.length > 0
        ? [
            { header: 'Mã HV', key: 'memberNo', width: 16 },
            { header: 'Tên hội viên', key: 'memberName', width: 26 },
            { header: 'SĐT', key: 'phoneNo', width: 15 },
            { header: 'Đại lý ĐK', key: 'dlCodeRegis', width: 14 },
          ]
        : [
            { header: 'Nghiệp vụ quét lô', key: 'batchType', width: 34 },
            { header: 'Số lượng', key: 'count', width: 14, align: 'right' },
            { header: 'Trạng thái', key: 'status', width: 20 },
          ],
      rows: batchExportRows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'DANH SÁCH QUÉT TÍCH ĐIỂM MUA XE & SINH NHẬT',
      subtitle: `${addCands.length} ứng viên mua xe · ${bdayCands.length} chính sách sinh nhật`,
      fileName: 'tich-diem-mua-xe-sinh-nhat.pdf',
      columns: addCands.length > 0
        ? [
            { header: 'Mã HV', key: 'memberNo', width: 16 },
            { header: 'Tên hội viên', key: 'memberName', width: 28 },
            { header: 'SĐT', key: 'phoneNo', width: 16 },
            { header: 'Đại lý', key: 'dlCodeRegis', width: 14 },
          ]
        : [
            { header: 'Nghiệp vụ quét lô', key: 'batchType', width: 36 },
            { header: 'Số lượng', key: 'count', width: 14, align: 'right' },
            { header: 'Trạng thái', key: 'status', width: 22 },
          ],
      rows: batchExportRows
    })
  }, [addCands, bdayCands.length])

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
