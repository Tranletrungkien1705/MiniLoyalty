import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fmtDateTime, fmtNum } from '../api'
import { RankBadge, StatusBadge } from '../components/UiKit'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'

const RANK_COLORS = { I: '#64748b', N: '#0ea5e9', S: '#9ca3af', G: '#f59e0b', P: '#7c3aed' }

export default function DashboardPage() {
  const nav = useNavigate()
  const [summary, setSummary] = useState(null)
  const [dash, setDash] = useState(null)
  const [err, setErr] = useState('')

  useEffect(() => {
    Promise.allSettled([api.loyaltySummary(), api.dashboard()]).then(([sRes, dRes]) => {
      if (sRes.status === 'fulfilled') setSummary(sRes.value)
      else setErr(sRes.reason?.message || 'Lỗi tải tổng quan')
      if (dRes.status === 'fulfilled') setDash(dRes.value)
    })
  }, [])

  const cards = [
    { label: 'Hội viên Loyalty (Crd_Member)', val: summary?.crdMembers, to: '/crd-members', hint: `${summary?.crdMembersApproved ?? 0} đã duyệt · ${summary?.crdMembersPending ?? 0} chờ xử lý` },
    { label: 'Thẻ thành viên (Crd_Card)', val: summary?.crdCards, to: '/crd-cards', hint: `${summary?.crdCardsApproved ?? 0} thẻ đang hoạt động` },
    { label: 'Tổng điểm khả dụng', val: summary?.totalPointAvail, to: '/transactions', hint: `Điểm xét hạng: ${fmtNum(summary?.totalPointRank ?? 0)}` },
    { label: 'Giao dịch điểm thẻ', val: summary?.cardTxCount, to: '/transactions', hint: 'Tích điểm · Tiêu điểm · Ưu đãi' },
    { label: 'Quyết toán Dịch vụ RO', val: summary?.roDeals, to: '/transactions', hint: 'Form đa dòng Crd_DealSerRO' },
    { label: 'Chương trình Ưu đãi', val: summary?.promotions, to: '/promotions', hint: `${summary?.voucherPrograms ?? 0} CT Voucher xe mới` },
    { label: 'Voucher Hội viên hiệu lực', val: summary?.vouchersActive, to: '/promotions', hint: 'Crd_MemberVoucher · Issue & Use' },
    { label: 'Đại lý (Mst_DealerCP)', val: summary?.dealers, to: '/catalog/mst-dealer-c-p', hint: `${summary?.reqRegs ?? 0} hồ sơ đăng ký Online` },
    { label: 'Tài khoản Hệ thống (Sys_User)', val: summary?.sysUsers, to: '/catalog/sys-user', hint: `Tổng ${CATALOG_REGISTRY.length} phân hệ 1:1` },
  ]

  const byType = summary?.byCardType || []
  const maxCnt = Math.max(1, ...byType.map(x => x.count || 0))

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title" style={{ fontSize: 18 }}>
              Tổng quan Hệ thống MiniLoyalty <span className="pill">port 1:1 2022.7.Loyalty — React SPA</span>
            </h1>
            <div className="muted" style={{ marginTop: 4 }}>
              Đầy đủ 79 phân hệ PortControllers · Quản lý Hội viên, Thẻ, Tích/Đổi điểm RO đa dòng, Chương trình KM/Voucher, Báo cáo đối soát &amp; Phân quyền.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => nav('/crd-members')}>+ Đăng ký Hội viên</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>+ Tích điểm / RO</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/promotions')}>+ CT Ưu đãi / Voucher</button>
            <button type="button" className="btn gray sm" onClick={() => nav('/reports')}>Báo cáo đối soát</button>
          </div>
        </div>
        {err && <div className="flash err">{err}</div>}
      </div>

      <div className="kpi-grid">
        {cards.map((c, i) => (
          <div className="kpi" key={i} onClick={() => nav(c.to)}>
            <div className="l">{c.label}</div>
            <div className="v">{summary ? fmtNum(c.val) : '…'}</div>
            <div className="s">{c.hint} →</div>
          </div>
        ))}
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1.4fr', gap: 16 }}>
        <div className="card">
          <div className="card-header">
            <h3 className="card-title">Phân bổ Thẻ theo Hạng (Mst_CardType)</h3>
            <button type="button" className="btn xs ghost" onClick={() => nav('/crd-cards')}>Xét hạng thẻ →</button>
          </div>
          {byType.length === 0 ? <div className="muted">Đang tải...</div> : byType.map(x => (
            <div className="bar-row" key={x.cardType}>
              <div><RankBadge rank={x.cardType} /></div>
              <div className="bar-track">
                <div className="bar-fill" style={{ width: `${Math.max(4, (x.count / maxCnt) * 100)}%`, background: RANK_COLORS[x.cardType] || 'var(--primary)' }} />
              </div>
              <div className="right"><b>{fmtNum(x.count)}</b> thẻ</div>
            </div>
          ))}
          {dash?.byRank && (
            <div style={{ marginTop: 14, paddingTop: 10, borderTop: '1px solid var(--border)' }}>
              <div className="muted" style={{ fontSize: 12, marginBottom: 6 }}>
                Loyalty cơ bản (`/api/v1/dashboard`): <b>{fmtNum(dash.members)}</b> hội viên · <b>{fmtNum(dash.activePoints)}</b> điểm khả dụng
              </div>
              <button type="button" className="btn xs gray" onClick={() => nav('/quick-loyalty')}>Mở Loyalty nhanh (/api/v1) →</button>
            </div>
          )}
        </div>

        <div className="card">
          <div className="card-header">
            <h3 className="card-title">Giao dịch Điểm thẻ gần nhất (Crd_CardTransaction)</h3>
            <button type="button" className="btn xs ghost" onClick={() => nav('/transactions')}>Xem tất cả →</button>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>RefNo</th><th>Hội viên</th><th>Hạng</th><th>Loại GD</th><th className="right">Điểm</th><th>Thời gian</th></tr>
              </thead>
              <tbody>
                {(summary?.recentTx || []).map(t => (
                  <tr key={t.autoId}>
                    <td className="mono">{t.refNo}</td>
                    <td className="mono">{t.memberNo}</td>
                    <td><RankBadge rank={t.cardTypeUse} /></td>
                    <td><StatusBadge value={t.dealPointType} /></td>
                    <td className="right" style={{ fontWeight: 700, color: (t.pointChTotal || 0) >= 0 ? 'var(--success)' : 'var(--danger)' }}>
                      {(t.pointChTotal || 0) >= 0 ? '+' : ''}{fmtNum(t.pointChTotal)}
                    </td>
                    <td className="muted" style={{ fontSize: 11.5 }}>{fmtDateTime(t.createDTimeUTC)}</td>
                  </tr>
                ))}
                {(!summary?.recentTx || summary.recentTx.length === 0) && (
                  <tr><td colSpan={6} className="center muted" style={{ padding: 16 }}>Chưa có giao dịch.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <h3 className="card-title">Quy trình Nghiệp vụ Loyalty Chuẩn Đầu-Cuối</h3>
        </div>
        <div className="row" style={{ flexWrap: 'wrap', gap: 8 }}>
          <button type="button" className="btn ghost sm" onClick={() => nav('/catalog/mst-dealer-c-p')}>1. Đại lý &amp; Chính sách</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/crd-members')}>2. Đăng ký &amp; Duyệt Hội viên</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/crd-cards')}>3. Thẻ &amp; Đặc cách / Xét hạng</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/promotions')}>4. CT Ưu đãi &amp; Voucher</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>5. Tích/Tiêu điểm &amp; Quyết toán RO</button>
          <span className="muted">→</span>
          <button type="button" className="btn ghost sm" onClick={() => nav('/reports')}>6. Báo cáo Đối soát Kỳ (Rpt*)</button>
        </div>
      </div>
    </div>
  )
}
