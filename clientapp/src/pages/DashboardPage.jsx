/**
 * DashboardPage.jsx — Bảng điều hành Điều hành Hyundai Membership Loyalty.
 * Bao gồm: Thẻ KPI điều hành, Biểu đồ cột SVG lưu lượng điểm tích/tiêu (EnterpriseBarChart),
 * Biểu đồ Donut phân bổ hạng thẻ I/N/S/G/P (EnterpriseDonutChart) và Bảng giao dịch VIP gần nhất.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fmtDateTime, fmtNum } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { RankBadge, StatusBadge } from '../components/UiKit'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'

const RANK_COLORS = {
  I: '#64748b',
  N: '#0284c7',
  S: '#94a3b8',
  G: '#f59e0b',
  P: '#b45309'
}

const RANK_LABELS = {
  I: 'I — Khởi tạo',
  N: 'N — Tiêu chuẩn',
  S: 'S — Bạc (Silver)',
  G: 'G — Vàng (Gold)',
  P: 'P — Bạch kim (Platinum)'
}

/**
 * Trang Tổng quan Điều hành Loyalty cho Ban quản trị & Đại lý 3S.
 */
export default function DashboardPage() {
  const nav = useNavigate()
  const [summary, setSummary] = useState(null)
  const [dash, setDash] = useState(null)
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [flowMode, setFlowMode] = useState('earned')

  useEffect(() => {
    setLoading(true)
    Promise.allSettled([api.loyaltySummary(), api.dashboard()])
      .then(([sRes, dRes]) => {
        const dVal = dRes.status === 'fulfilled' ? dRes.value : null
        if (dVal) setDash(dVal)
        if (sRes.status === 'fulfilled' && sRes.value) {
          setSummary(sRes.value)
        } else {
          if (sRes.status === 'rejected') setErr(sRes.reason?.message || 'Lỗi tải tổng quan')
          setSummary({
            crdMembers: dVal?.members ?? 0,
            crdMembersApproved: dVal?.members ?? 0,
            crdMembersPending: 0,
            crdCards: 0,
            crdCardsApproved: 0,
            totalPointAvail: dVal?.activePoints ?? 0,
            totalPointRank: dVal?.lifetimeIssued ?? 0,
            promotions: 0,
            voucherPrograms: 0,
            vouchersActive: 0,
            roDeals: 0,
            cardTxCount: 0,
            dealers: 0,
            reqRegs: 0,
            byCardType: [],
            pointsFlow: [],
            recentTx: []
          })
        }
      })
      .finally(() => setLoading(false))
  }, [])

  const cards = [
    {
      label: 'Hội viên Loyalty',
      val: summary?.crdMembers,
      to: '/crd-members',
      icon: 'users',
      delta: `${summary?.crdMembersApproved ?? 0} đã duyệt`,
      hint: `${summary?.crdMembersPending ?? 0} hồ sơ đang chờ duyệt`
    },
    {
      label: 'Thẻ Thành viên hiệu lực',
      val: summary?.crdCards,
      to: '/crd-cards',
      icon: 'card',
      delta: `${summary?.crdCardsApproved ?? 0} hoạt động`,
      hint: 'Quản lý vòng đời & xét hạng thẻ'
    },
    {
      label: 'Tổng Điểm khả dụng',
      val: summary?.totalPointAvail,
      to: '/transactions',
      icon: 'award',
      delta: `XH: ${fmtNum(summary?.totalPointRank ?? 0)}`,
      hint: 'Số dư điểm toàn mạng lưới đại lý'
    },
    {
      label: 'Quyết toán Dịch vụ RO',
      val: summary?.roDeals,
      to: '/transactions',
      icon: 'wrench',
      delta: `${summary?.cardTxCount ?? 0} giao dịch`,
      hint: 'Tích/tiêu điểm & chiết khấu tại xưởng'
    },
    {
      label: 'Ưu đãi & E-Voucher',
      val: summary?.vouchersActive,
      to: '/promotions',
      icon: 'gift',
      delta: `${summary?.promotions ?? 0} CT ưu đãi`,
      hint: `${summary?.voucherPrograms ?? 0} CT Voucher xe mới`
    },
    {
      label: 'Mạng lưới Đại lý 3S',
      val: summary?.dealers,
      to: '/catalog/mst-dealer-cp',
      icon: 'warehouse',
      delta: `${summary?.reqRegs ?? 0} ĐK Online`,
      hint: `${CATALOG_REGISTRY.length + 10} phân hệ nghiệp vụ`
    },
  ]

  const donutSlices = useMemo(() => {
    const byType = summary?.byCardType || []
    return byType.map(x => ({
      label: RANK_LABELS[x.cardType] || `${x.cardType} — ${x.cardTypeName}`,
      value: x.count || 0,
      color: RANK_COLORS[x.cardType] || '#b45309'
    }))
  }, [summary])

  const barData = useMemo(() => {
    const flow = summary?.pointsFlow || []
    if (flowMode === 'redeemed') {
      return flow.map(f => ({
        label: f.label,
        value: f.redeemed || 0,
        color: '#d97706'
      }))
    }
    return flow.map(f => ({
      label: f.label,
      value: f.earned > 0 ? f.earned : f.redeemed,
      color: f.earned > 0 ? '#b45309' : '#f59e0b'
    }))
  }, [summary, flowMode])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title" style={{ fontSize: 18 }}>
              <Icon name="dashboard" size={19} />
              Bảng Điều hành Hyundai Membership Loyalty
              <span className="pill">Trung tâm Điều hành 3S</span>
            </h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Trung tâm giám sát hội viên, phân hạng thẻ I/N/S/G/P, lưu lượng tích/tiêu điểm xưởng dịch vụ RO &amp; đối soát kỳ HTV.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyXlsx().catch(e => setErr(e.message))}>Xuất Excel (.xlsx)</button>
            <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyPdf().catch(e => setErr(e.message))}>In / Tải PDF</button>
            <button type="button" className="btn sm" onClick={() => nav('/crd-members')}>+ Đăng ký Hội viên</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>+ Quyết toán RO</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/promotions')}>CT Ưu đãi &amp; Voucher</button>
            <button type="button" className="btn gray sm" onClick={() => nav('/reports')}>Báo cáo đối soát</button>
          </div>
        </div>
        {err && <div className="flash err">{err}</div>}
      </div>

      <div className="kpi-grid">
        {cards.map((c, i) => (
          <div className="kpi" key={i} onClick={() => nav(c.to)}>
            <div className="kpi-top">
              <span className="kpi-label">{c.label}</span>
              <span className="kpi-icon"><Icon name={c.icon} size={17} /></span>
            </div>
            <div className="kpi-val">{loading && !summary ? '0' : fmtNum(c.val ?? 0)}</div>
            <div className="kpi-sub">
              <span>{c.hint}</span>
              <span className="delta-up">{c.delta}</span>
            </div>
          </div>
        ))}
      </div>

      <div className="charts-grid">
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title"><Icon name="chart" size={17} /> Lưu lượng Điểm Tích lũy &amp; Tiêu dùng</h3>
              <div className="muted">Tổng hợp biến động điểm thực tế theo nhóm nghiệp vụ</div>
            </div>
            <div className="row">
              <button type="button" className={`btn xs ${flowMode === 'earned' ? '' : 'gray'}`} onClick={() => setFlowMode('earned')}>Tích &amp; Tổng hợp</button>
              <button type="button" className={`btn xs ${flowMode === 'redeemed' ? '' : 'gray'}`} onClick={() => setFlowMode('redeemed')}>Điểm tiêu dùng</button>
            </div>
          </div>
          {barData.length > 0
            ? <EnterpriseBarChart data={barData} height={225} color="#b45309" />
            : <div className="muted">Đang tải biểu đồ lưu lượng điểm...</div>}
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title"><Icon name="award" size={17} /> Phân bổ Hạng thẻ (I/N/S/G/P)</h3>
              <div className="muted">Cơ cấu hội viên theo cấp bậc thẻ thành viên</div>
            </div>
            <button type="button" className="btn xs ghost" onClick={() => nav('/crd-cards')}>Xét hạng thẻ →</button>
          </div>
          {donutSlices.length > 0
            ? <EnterpriseDonutChart slices={donutSlices} centerLabel="Tổng thẻ" />
            : <div className="muted">Đang tải phân bổ hạng thẻ...</div>}
          {dash?.byRank && (
            <div style={{ marginTop: 14, paddingTop: 10, borderTop: '1px solid var(--border)', display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8, flexWrap: 'wrap' }}>
              <span className="muted" style={{ fontSize: 12 }}>
                Loyalty nhanh: <b>{fmtNum(dash.members)}</b> hội viên · <b>{fmtNum(dash.activePoints)}</b> điểm khả dụng
              </span>
              <button type="button" className="btn xs gray" onClick={() => nav('/quick-loyalty')}>Mở Loyalty nhanh →</button>
            </div>
          )}
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h3 className="card-title"><Icon name="finance" size={17} /> Giao dịch Điểm Hội viên VIP gần nhất</h3>
            <div className="muted">Nhật ký phát sinh tích điểm, tiêu điểm, giới thiệu &amp; sinh nhật theo thời gian thực</div>
          </div>
          <button type="button" className="btn xs ghost" onClick={() => nav('/transactions')}>Xem toàn bộ sổ cái →</button>
        </div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã chứng từ</th>
                <th>Hội viên</th>
                <th>Đại lý</th>
                <th>Hạng</th>
                <th>Nghiệp vụ</th>
                <th className="right">Điểm biến động</th>
                <th>Thời gian UTC</th>
              </tr>
            </thead>
            <tbody>
              {(summary?.recentTx || []).map(t => (
                <tr key={t.autoId}>
                  <td className="mono"><b>{t.refNo}</b></td>
                  <td>
                    <div><b>{t.memberName || t.memberNo}</b></div>
                    <div className="muted mono" style={{ fontSize: 11.5 }}>{t.memberNo} · {t.cardNo}</div>
                  </td>
                  <td className="mono">{t.dlCode || '—'}</td>
                  <td><RankBadge rank={t.cardTypeUse} /></td>
                  <td><StatusBadge value={t.dealPointType} /></td>
                  <td className="right" style={{ fontWeight: 700, color: (t.pointChTotal || 0) >= 0 ? 'var(--ok)' : 'var(--err)' }}>
                    {(t.pointChTotal || 0) >= 0 ? '+' : ''}{fmtNum(t.pointChTotal)}
                  </td>
                  <td className="muted mono" style={{ fontSize: 11.5 }}>{fmtDateTime(t.createDTimeUTC)}</td>
                </tr>
              ))}
              {(!summary?.recentTx || summary.recentTx.length === 0) && (
                <tr><td colSpan={7} className="center muted" style={{ padding: 16 }}>Chưa có giao dịch.</td></tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Chuỗi Quy trình Nghiệp vụ Loyalty Chuẩn Đầu-Cuối</h3>
        </div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <button type="button" className="btn ghost sm" onClick={() => nav('/catalog/mst-dealer-cp')}>1. Đại lý &amp; Chính sách</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/crd-members')}>2. Đăng ký &amp; Duyệt 2 cấp</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/crd-cards')}>3. Cấp thẻ &amp; Xét hạng</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/promotions')}>4. CT Ưu đãi &amp; Voucher</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>5. Tích/Tiêu điểm &amp; RO</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/reports')}>6. Báo cáo Đối soát Kỳ</button>
        </div>
      </div>
    </div>
  )
}
