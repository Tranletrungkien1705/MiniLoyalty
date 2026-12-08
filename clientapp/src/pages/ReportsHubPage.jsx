import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, fmtMoney, fmtNum, monthIso } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { Flash, Pager, PickerField } from '../components/UiKit'

const REPORTS = [
  { id: 'biLiability', code: 'BI_Liability_Clearing', title: 'BI Nghĩa vụ Điểm & Bù trừ Đại lý', path: '/api/bi/liability-redemption', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'summary', code: 'Rpt_PeriodSummary', title: 'Tổng hợp Đối soát Kỳ (Summary)', path: '/api/rpt-period-summary/search', listKey: 'lst_Rpt_PeriodSummary', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'dtl', code: 'Rpt_PeriodSummaryDtl', title: 'Chi tiết Đối soát theo Ngày (Dtl)', path: '/api/rpt-period-summary/detail', listKey: 'lst_Rpt_PeriodSummaryDtl', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'dtl01', code: 'Rpt_PeriodSummaryDtl_01', title: 'Chi tiết Đối soát Mở rộng (Dtl_01)', path: '/api/rpt-period-summary/detail-01', listKey: 'lst_Rpt_PeriodSummaryDtl_01', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'tx', code: 'Rpt_PeriodSummary_Tx', title: 'Giao dịch trong Kỳ (Transaction)', path: '/api/rpt-period-summary/transaction', listKey: 'lst_Rpt_PeriodSummary_Transaction', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'txExc', code: 'Rpt_PeriodSummary_TxExc', title: 'Giao dịch Đặc cách chéo ĐL', path: '/api/rpt-period-summary/transaction-exceptionally', listKey: 'lst_Rpt_PeriodSummary_TransactionExceptionally', filters: ['PeriodMonth', 'DLCodeExceptionally'] },
  { id: 'txDtl', code: 'Crd_CardTransaction_Dtl', title: 'Chi tiết Giao dịch Điểm & Chiết khấu', path: '/api/rpt-period-summary/transaction-detail', listKey: 'lst_Crd_CardTransaction', filters: ['DLCode', 'DealPointType', 'CreateDTimeUTCFrom', 'CreateDTimeUTCTo'] },
  { id: 'decInst', code: 'RptPE_DecreaseInst', title: 'Phân bổ Giảm điểm Hết hạn', path: '/api/rpt-period-summary/decrease-inst', listKey: 'lst_RptPE_CrdTransationDeCreaseInstPeriodDtl', filters: ['DLCPCode', 'PeriodMonth'] },
  { id: 'master', code: 'Rpt_MasterData', title: 'Báo cáo Tổng hợp MasterData', path: '/api/rpt-master-data/get', listKey: 'lst_Rpt_MasterData', filters: ['DLCode'] },
  { id: 'txInc', code: 'Crd_CardTxIncrease', title: 'Sổ cái Tích điểm (Increase)', path: '/api/crd-card-tx-increase/search', listKey: 'lst_Crd_CardTransactionInCrease', filters: ['MemberNo', 'DLCode', 'PeriodMonth'] },
  { id: 'svcTurn', code: 'Crd_CardTxServiceTurn', title: 'Lượt Dịch vụ (ServiceTurn)', path: '/api/crd-card-tx-serviceturn/search', listKey: 'lst_Crd_CardTransactionServiceTurn', filters: ['MemberNo', 'DLCode'] },
  { id: 'discount', code: 'Crd_MemberDiscountTx', title: 'Giao dịch Chiết khấu RO', path: '/api/crd-member-discount-tx/search', listKey: 'lst_Crd_MemberDiscountTransaction', filters: ['MemberNo', 'DLCode'] },
  { id: 'vcTx', code: 'Crd_MemberVoucherTx', title: 'Báo cáo Giao dịch Voucher', path: '/api/crd-member-voucher-transaction/report', listKey: 'lst_Crd_MemberVoucherTransaction', filters: ['DLCode', 'VoucherNo'] },
]

const TIER_COLORS = { I: '#64748b', N: '#0284c7', S: '#94a3b8', G: '#f59e0b', P: '#b45309' }

export default function ReportsHubPage() {
  const [sp] = useSearchParams()
  const urlId = sp.get('id')
  const [selectedId, setSelectedId] = useState(REPORTS.some(r => r.id === urlId) ? urlId : REPORTS[0].id)

  useEffect(() => {
    const id = sp.get('id')
    if (id && REPORTS.some(r => r.id === id)) setSelectedId(id)
  }, [sp])
  const [filters, setFilters] = useState({})
  const [rows, setRows] = useState([])
  const [biData, setBiData] = useState(null)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const active = useMemo(() => REPORTS.find(r => r.id === selectedId) || REPORTS[0], [selectedId])
  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const run = async (rpt = active, flt = filters) => {
    setLoading(true); setMsg(null)
    try {
      if (rpt.id === 'biLiability') {
        const res = await api.biLiabilityRedemption({ periodMonth: flt.PeriodMonth || monthIso(), dlcpCode: flt.DLCPCode || undefined })
        setBiData(res)
        setRows(res?.byDealer || [])
      } else {
        setBiData(null)
        const res = await api.call(rpt.path, 'GET', flt)
        const dataObj = res.data || res
        let arr = dataObj?.[rpt.listKey]
        if (!Array.isArray(arr)) {
          for (const k of Object.keys(dataObj || {})) {
            if (Array.isArray(dataObj[k])) { arr = dataObj[k]; break }
          }
        }
        setRows(Array.isArray(arr) ? arr : [])
      }
      setPage(1)
    } catch (e) { flash(false, e.message); setRows([]) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setFilters({}); setPage(1); run(active, {})
  }, [active.id])

  const runPeriodClearing = async () => {
    try {
      const r = await api.biRunPeriodClearing({ periodMonth: filters.PeriodMonth || monthIso() })
      flash(true, `Đã chạy Engine Đối soát Bù trừ kỳ ${r.periodMonth} cho ${r.dealersProcessed} đại lý!`)
      run(active, filters)
    } catch (e) { flash(false, e.message) }
  }

  const cols = useMemo(() => {
    if (active.id === 'biLiability') {
      return [
        'dlcpCode', 'dlcpName', 'roCount', 'aColEarnedVnd', 'bColRedeemedVnd',
        'cColExceptionPayableVnd', 'dColExceptionReceivableVnd', 'eColHtvSubsidyVnd',
        'netClearingVnd', 'fColPayableVnd', 'gColReceivableVnd', 'outstandingPoints', 'liabilityVnd'
      ]
    }
    if (rows.length === 0) return []
    return Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  }, [rows, active.id])

  const colHeaderMap = {
    dlcpCode: 'Mã ĐL',
    dlcpName: 'Tên Đại lý 3S',
    roCount: 'Số RO',
    aColEarnedVnd: 'A (Tích tại ĐL)',
    bColRedeemedVnd: 'B (Tiêu tại ĐL)',
    cColExceptionPayableVnd: 'C (ĐC Nộp)',
    dColExceptionReceivableVnd: 'D (ĐC Nhận)',
    eColHtvSubsidyVnd: 'E (HTV Tài trợ)',
    netClearingVnd: 'Net (A-B+C-D+E)',
    fColPayableVnd: 'F (ĐL Nộp quỹ)',
    gColReceivableVnd: 'G (ĐL Nhận hoàn)',
    outstandingPoints: 'Điểm tồn ĐL',
    liabilityVnd: 'Nghĩa vụ Nợ (VNĐ)'
  }

  const pagedRows = useMemo(() => rows.slice((page - 1) * pageSize, page * pageSize), [rows, page, pageSize])

  const trendBars = useMemo(() => {
    return (biData?.monthlyTrend || []).map(t => ({
      label: t.month,
      value: t.earnedPoints || 0,
      color: '#00703c'
    }))
  }, [biData])

  const tierSlices = useMemo(() => {
    return (biData?.byTier || []).map(t => ({
      label: `${t.cardType} — ${t.cardTypeName}`,
      value: t.activePoints || 0,
      color: TIER_COLORS[t.cardType] || '#b45309'
    }))
  }, [biData])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '290px 1fr', gap: 16, alignItems: 'start' }}>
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
            <div className="muted">Đối soát số liệu tài chính, dự phòng nợ điểm và kết xuất báo cáo chuẩn vận hành đại lý</div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => run(active, filters)}>Chạy báo cáo</button>
            {active.id === 'biLiability' && (
              <button type="button" id="btn-run-clearing" className="btn info sm" onClick={runPeriodClearing}>Chạy Engine Bù trừ Kỳ</button>
            )}
            <button
              type="button"
              id="btn-export-phan-bo-diem-xlsx"
              className="btn ghost sm"
              onClick={() => api.exportBaoCaoPhanBoDiemXlsx({
                periodMonth: filters.PeriodMonth || monthIso(),
                dlcpCode: filters.DLCPCode || filters.DLCode || undefined
              }).catch(e => flash(false, e.message))}
            >
              BaoCaoPhanBoDiem.xlsx
            </button>
            <button
              type="button"
              id="btn-export-phan-bo-diem-pdf"
              className="btn ghost sm"
              onClick={() => api.exportBaoCaoPhanBoDiemPdf({
                periodMonth: filters.PeriodMonth || monthIso(),
                dlcpCode: filters.DLCPCode || filters.DLCode || undefined
              }).catch(e => flash(false, e.message))}
            >
              PDF Phân bổ Điểm
            </button>
            <button
              type="button"
              className="btn ghost sm"
              disabled={rows.length === 0}
              onClick={() => api.exportTableXlsx({
                title: active.title,
                sheetName: active.code,
                fileName: `${active.code}.xlsx`,
                columns: cols.map(c => ({ header: colHeaderMap[c] || c, key: c, width: 20 })),
                rows
              }).catch(e => flash(false, e.message))}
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
                columns: cols.slice(0, 10).map(c => ({ header: colHeaderMap[c] || c, key: c, width: 16 })),
                rows
              }).catch(e => flash(false, e.message))}
            >
              In / Tải PDF
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {active.id === 'biLiability' && biData && (
          <>
            <div className="kpi-grid" style={{ marginBottom: 16 }}>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Nghĩa vụ Nợ điểm Gộp</span><span className="kpi-icon"><Icon name="finance" size={16} /></span></div>
                <div className="kpi-val">{fmtMoney(biData.grossPointLiabilityVnd)}</div>
                <div className="kpi-sub"><span>{fmtNum(biData.totalActivePoints)} điểm khả dụng</span><span className="delta-up">{biData.totalMembers} HV</span></div>
              </div>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Dự phòng Kế toán Ròng</span><span className="kpi-icon"><Icon name="shield" size={16} /></span></div>
                <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtMoney(biData.netAccountingReserveVnd)}</div>
                <div className="kpi-sub"><span>Sau trừ tỷ lệ Breakage</span><span className="pill">{biData.breakageRatePct}%</span></div>
              </div>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Tỷ lệ Tiêu điểm (Redemption)</span><span className="kpi-icon"><Icon name="award" size={16} /></span></div>
                <div className="kpi-val">{biData.redemptionRatePct}%</div>
                <div className="kpi-sub"><span>Tiêu: {fmtNum(biData.totalRedeemedPoints)}</span><span>Tích: {fmtNum(biData.totalEarnedPoints)}</span></div>
              </div>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Điểm Hết hạn / Nợ âm</span><span className="kpi-icon"><Icon name="chart" size={16} /></span></div>
                <div className="kpi-val" style={{ color: 'var(--warn)' }}>{fmtNum(biData.totalExpiredOrCancelledPoints)}</div>
                <div className="kpi-sub"><span>Nợ ví âm: {fmtNum(biData.totalPointDebt)} điểm</span></div>
              </div>
            </div>

            <div className="charts-grid" style={{ marginBottom: 16 }}>
              <div className="card" style={{ marginBottom: 0 }}>
                <div className="card-header"><h3 className="card-title">Xu hướng Tích điểm theo Tháng</h3></div>
                {trendBars.length > 0 ? <EnterpriseBarChart data={trendBars} height={210} color="#00703c" /> : <div className="muted">Chưa đủ dữ liệu theo tháng.</div>}
              </div>
              <div className="card" style={{ marginBottom: 0 }}>
                <div className="card-header"><h3 className="card-title">Cơ cấu Nợ điểm theo Hạng thẻ</h3></div>
                {tierSlices.length > 0 ? <EnterpriseDonutChart slices={tierSlices} centerLabel="Điểm tồn" /> : <div className="muted">Chưa có dữ liệu hạng thẻ.</div>}
              </div>
            </div>
          </>
        )}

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
                  placeholder={fn === 'PeriodMonth' ? monthIso() : ''}
                  onChange={e => setFilters(p => ({ ...p, [fn]: e.target.value }))}
                />
              </div>
            )
          })}
          <button type="button" className="btn gray sm" onClick={() => { setFilters({}); run(active, {}) }}>Làm mới</button>
        </div>

        <div className="muted" style={{ marginBottom: 8 }}>
          {loading ? 'Đang truy vấn...' : `Kết quả: ${rows.length} bản ghi · Đang hiển thị ${cols.length} cột.`}
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>{cols.length > 0 ? cols.map(c => <th key={c}>{colHeaderMap[c] || c}</th>) : <th>Dữ liệu</th>}</tr>
            </thead>
            <tbody>
              {!loading && rows.length === 0 && <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 20 }}>Không có dữ liệu phù hợp.</td></tr>}
              {pagedRows.map((r, i) => (
                <tr key={i}>
                  {cols.map(c => {
                    const v = r[c]
                    const isMoney = active.id === 'biLiability' && c.toLowerCase().includes('vnd')
                    const isNum = typeof v === 'number' && !isMoney
                    return (
                      <td key={c} className={isMoney || isNum ? 'right tnum' : ''}>
                        {v === null || v === undefined ? '—' : isMoney ? fmtMoney(v) : isNum ? fmtNum(v) : String(v)}
                      </td>
                    )
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={page} pageSize={pageSize} total={rows.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
      </div>
    </div>
  )
}
