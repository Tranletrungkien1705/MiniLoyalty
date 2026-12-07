import React, { useEffect, useMemo, useState } from 'react'
import { api, downloadCsv, exportRowsToCsv } from '../api'
import { Flash, PickerField } from '../components/UiKit'

const REPORTS = [
  { id: 'summary', code: 'Rpt_PeriodSummary', title: 'Tổng hợp Đối soát Kỳ (Summary)', path: '/api/rpt-period-summary/search', listKey: 'lst_Rpt_PeriodSummary', exportPath: '/api/rpt-period-summary/export', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'dtl', code: 'Rpt_PeriodSummaryDtl', title: 'Chi tiết Đối soát theo Ngày (Dtl)', path: '/api/rpt-period-summary/detail', listKey: 'lst_Rpt_PeriodSummaryDtl', exportPath: '/api/rpt-period-summary/export-dtl', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'dtl01', code: 'Rpt_PeriodSummaryDtl_01', title: 'Chi tiết Đối soát Mở rộng (Dtl_01)', path: '/api/rpt-period-summary/detail-01', listKey: 'lst_Rpt_PeriodSummaryDtl_01', exportPath: '/api/rpt-period-summary/export-dtl-01', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'tx', code: 'Rpt_PeriodSummary_Tx', title: 'Giao dịch trong Kỳ (Transaction)', path: '/api/rpt-period-summary/transaction', listKey: 'lst_Rpt_PeriodSummary_Transaction', exportPath: '/api/rpt-period-summary/export-transaction', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'txExc', code: 'Rpt_PeriodSummary_TxExc', title: 'Giao dịch Đặc cách chéo ĐL', path: '/api/rpt-period-summary/transaction-exceptionally', listKey: 'lst_Rpt_PeriodSummary_TransactionExceptionally', exportPath: '/api/rpt-period-summary/export-transaction-exceptionally', filters: ['PeriodMonth', 'DLCodeExceptionally'] },
  { id: 'txDtl', code: 'Crd_CardTransaction_Dtl', title: 'Chi tiết Giao dịch Điểm & Chiết khấu', path: '/api/rpt-period-summary/transaction-detail', listKey: 'lst_Crd_CardTransaction', exportPath: '/api/rpt-period-summary/export-transaction-detail', filters: ['DLCode', 'DealPointType', 'CreateDTimeUTCFrom', 'CreateDTimeUTCTo'] },
  { id: 'decInst', code: 'RptPE_DecreaseInst', title: 'Phân bổ Giảm điểm Hết hạn', path: '/api/rpt-period-summary/decrease-inst', listKey: 'lst_RptPE_CrdTransationDeCreaseInstPeriodDtl', exportPath: '', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'master', code: 'Rpt_MasterData', title: 'Báo cáo Tổng hợp MasterData', path: '/api/rpt-master-data/get', listKey: 'lst_Rpt_MasterData', exportPath: '', filters: ['DLCode'] },
  { id: 'txInc', code: 'Crd_CardTxIncrease', title: 'Sổ cái Tích điểm (Increase)', path: '/api/crd-card-tx-increase/search', listKey: 'lst_Crd_CardTransactionInCrease', exportPath: '/api/crd-card-tx-increase/export', filters: ['MemberNo', 'DLCode', 'PeriodMonth'] },
  { id: 'svcTurn', code: 'Crd_CardTxServiceTurn', title: 'Lượt Dịch vụ (ServiceTurn)', path: '/api/crd-card-tx-serviceturn/search', listKey: 'lst_Crd_CardTransactionServiceTurn', exportPath: '/api/crd-card-tx-serviceturn/export', filters: ['MemberNo', 'DLCode'] },
  { id: 'discount', code: 'Crd_MemberDiscountTx', title: 'Giao dịch Chiết khấu RO', path: '/api/crd-member-discount-tx/search', listKey: 'lst_Crd_MemberDiscountTransaction', exportPath: '/api/crd-member-discount-tx/export', filters: ['MemberNo', 'DLCode'] },
  { id: 'vcTx', code: 'Crd_MemberVoucherTx', title: 'Báo cáo Giao dịch Voucher', path: '/api/crd-member-voucher-transaction/report', listKey: 'lst_Crd_MemberVoucherTransaction', exportPath: '/api/crd-member-voucher-transaction/export-rpt', filters: ['DLCode', 'VoucherNo'] },
]

export default function ReportsHubPage() {
  const [selectedId, setSelectedId] = useState(REPORTS[0].id)
  const [filters, setFilters] = useState({})
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')

  const active = useMemo(() => REPORTS.find(r => r.id === selectedId) || REPORTS[0], [selectedId])

  const run = async (rpt = active, flt = filters) => {
    setLoading(true); setErr('')
    try {
      const res = await api.call(rpt.path, 'GET', flt)
      const dataObj = res.data || res
      let arr = dataObj?.[rpt.listKey]
      if (!Array.isArray(arr)) {
        for (const k of Object.keys(dataObj || {})) {
          if (Array.isArray(dataObj[k])) { arr = dataObj[k]; break }
        }
      }
      setRows(Array.isArray(arr) ? arr : [])
    } catch (e) { setErr(e.message); setRows([]) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setFilters({}); setErr(''); run(active, {})
  }, [active.id])

  const cols = useMemo(() => {
    if (rows.length === 0) return []
    return Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object').slice(0, 14)
  }, [rows])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '300px 1fr', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12, position: 'sticky', top: 68 }}>
        <h2 className="card-title" style={{ marginBottom: 10 }}>Trung tâm Báo cáo ({REPORTS.length})</h2>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
          {REPORTS.map(r => (
            <button
              key={r.id}
              type="button"
              onClick={() => setSelectedId(r.id)}
              style={{
                textAlign: 'left', padding: '8px 10px', borderRadius: 6, border: '1px solid',
                borderColor: active.id === r.id ? 'var(--brand)' : 'transparent',
                background: active.id === r.id ? 'var(--brand-soft)' : 'transparent', cursor: 'pointer'
              }}
            >
              <div className="mono" style={{ fontWeight: 700, fontSize: 12, color: active.id === r.id ? 'var(--primary)' : 'var(--ink)' }}>{r.code}</div>
              <div className="muted" style={{ fontSize: 11.5 }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">{active.title} <span className="pill">{active.code}</span></h1>
            <div className="muted">Đối soát số liệu và kết xuất báo cáo chuẩn vận hành đại lý</div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => run(active, filters)}>Chạy báo cáo</button>
            <button
              type="button"
              className="btn ghost sm"
              disabled={rows.length === 0}
              onClick={() => api.exportTableXlsx({
                title: active.title,
                sheetName: active.code,
                fileName: `${active.code}.xlsx`,
                columns: cols.map(c => ({ header: c, key: c, width: 20 })),
                rows
              }).catch(e => setErr(e.message))}
            >
              Xuất Excel (.xlsx)
            </button>
            <button
              type="button"
              className="btn ghost sm"
              disabled={rows.length === 0}
              onClick={() => api.exportTablePdf({
                title: active.title,
                subtitle: `Mã báo cáo: ${active.code} · ${rows.length} dòng`,
                fileName: `${active.code}.pdf`,
                columns: cols.slice(0, 10).map(c => ({ header: c, key: c, width: 16 })),
                rows
              }).catch(e => setErr(e.message))}
            >
              In / Tải PDF
            </button>
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => active.exportPath ? downloadCsv(active.exportPath, filters) : exportRowsToCsv(`${active.code}.csv`, rows)}
            >
              Xuất CSV
            </button>
          </div>
        </div>

        <div className="filter-bar">
          {active.filters.map(fn => {
            if (fn === 'DLCPCode' || fn === 'DLCode' || fn === 'DLCodeExceptionally') {
              return <div className="f-item" key={fn} style={{ minWidth: 180 }}><PickerField label={fn} type="dealer" value={filters[fn] || ''} onChange={v => setFilters(p => ({ ...p, [fn]: v }))} /></div>
            }
            if (fn === 'MemberNo') {
              return <div className="f-item" key={fn} style={{ minWidth: 180 }}><PickerField label="MemberNo" type="member" value={filters[fn] || ''} onChange={v => setFilters(p => ({ ...p, [fn]: v }))} /></div>
            }
            return (
              <div className="f-item" key={fn}>
                <label>{fn}</label>
                <input
                  type={fn.includes('DTime') ? 'date' : 'text'}
                  value={filters[fn] || ''}
                  placeholder={fn === 'PeriodMonth' ? '2026-08' : ''}
                  onChange={e => setFilters(p => ({ ...p, [fn]: e.target.value }))}
                />
              </div>
            )
          })}
          <button type="button" className="btn gray sm" onClick={() => { setFilters({}); run(active, {}) }}>Làm mới</button>
        </div>

        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

        <div className="muted" style={{ marginBottom: 8 }}>
          {loading ? 'Đang truy vấn...' : `Kết quả: ${rows.length} bản ghi.`}
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>{cols.length > 0 ? cols.map(c => <th key={c}>{c}</th>) : <th>Dữ liệu</th>}</tr>
            </thead>
            <tbody>
              {!loading && rows.length === 0 && <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 20 }}>Không có dữ liệu phù hợp.</td></tr>}
              {rows.slice(0, 100).map((r, i) => (
                <tr key={i}>{cols.map(c => <td key={c}>{r[c] === null || r[c] === undefined ? '—' : String(r[c])}</td>)}</tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
