// Loyalty overview: a treasure stage (scene/treasure.js) in the middle, the numbers stand around it. Each block loads and fails on its own.
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, fmtDateTime, fmtNum } from '../api'
import { StatusBadge } from '../components/UiKit'
import { VinaWorkflowMap } from '../vinacore-ui/index.js'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'
import { VinaScene } from '../scene/VinaScene.jsx'

const SOURCES = { sum: () => api.loyaltySummary(), fifo: () => api.fifoSummary() }
const TIERS = { I: 'Khởi tạo', N: 'Tiêu chuẩn', S: 'Bạc', G: 'Vàng', P: 'Bạch kim' }

function Part({ ready, failed, height, onRetry, children }) {
  return (
    <>
      {failed && (
        <p className="ts-fail" role="alert">
          {ready ? 'Chưa cập nhật được, đang hiện số liệu cũ.' : 'Không tải được phần này.'}{' '}
          <button type="button" className="ts-link" onClick={onRetry}>Thử lại</button>
        </p>
      )}
      {ready ? children : !failed && <div className="ts-wait" style={{ height }} role="status" aria-label="Đang tải" />}
    </>
  )
}

export default function DashboardPage() {
  const nav = useNavigate()
  const [data, setData] = useState({})
  const [failed, setFailed] = useState({})
  const { sum, fifo } = data
  const load = useCallback((key) => SOURCES[key]()
    .then((v) => { setData((o) => ({ ...o, [key]: v })); setFailed((f) => ({ ...f, [key]: false })) })
    .catch(() => setFailed((f) => ({ ...f, [key]: true }))), [])
  useEffect(() => {
    const all = () => Object.keys(SOURCES).forEach(load)
    all()
    window.addEventListener('vinacore:refresh', all)
    return () => window.removeEventListener('vinacore:refresh', all)
  }, [load])
  const part = (key) => ({ ready: data[key] != null, failed: failed[key], onRetry: () => load(key) })

  const workflowSteps = useMemo(() => ([
    {
      id: 'b1',
      stepNo: 1,
      phase: 'input',
      title: 'Đăng ký Hội viên & Cấp Thẻ Hạng',
      subtitle: 'Tiếp nhận hồ sơ hội viên, duyệt 2 cấp Đại lý/HTV & phát hành thẻ I/N/S/G/P.',
      role: 'CSKH',
      count: sum?.crdMembers,
      countLabel: 'hội viên',
      pendingCount: sum?.crdMembersPending,
      status: (sum?.crdMembersPending ?? 0) > 0 ? 'warn' : 'ok',
      to: '/crd-members',
      passLabel: 'Bước 2 · Chính sách Ưu đãi',
      passRoute: '/promotions?tab=promo',
      failLabel: 'Yêu cầu Đổi TT / Bổ sung',
      failRoute: '/catalog/crd-member-change-info',
    },
    {
      id: 'b2',
      stepNo: 2,
      phase: 'input',
      title: 'Chính sách Tích/Tiêu điểm & E-Voucher',
      subtitle: 'Thiết lập chương trình ưu đãi theo hạng thẻ, quy tắc tích điểm & cấp E-Voucher.',
      role: 'Marketing',
      count: sum && sum.promotions + sum.vouchersActive,
      countLabel: 'CT & voucher',
      status: 'ok',
      to: '/promotions?tab=promo',
    },
    {
      id: 'b3',
      stepNo: 3,
      phase: 'process',
      title: 'Tích điểm từ Lệnh Xưởng (RO) / Mua hàng',
      subtitle: 'Quyết toán đa dòng lệnh sửa chữa RO, tích điểm dịch vụ & mua xe mới.',
      role: 'Đại lý',
      count: sum?.roDeals,
      countLabel: 'lệnh RO',
      status: 'ok',
      to: '/transactions?tab=ro',
    },
    {
      id: 'b4',
      stepNo: 4,
      phase: 'process',
      title: 'Đổi điểm / Áp E-Voucher',
      subtitle: 'Ghi nhận tiêu điểm chiết khấu, đổi quà Loyalty & áp dụng E-Voucher tại xưởng.',
      role: 'Đại lý',
      count: sum?.cardTxCount,
      countLabel: 'giao dịch',
      status: 'ok',
      to: '/promotions?tab=usePromo',
      passLabel: 'Bước 5 · Duyệt 4 mắt',
      passRoute: '/transactions?tab=tx',
      failLabel: 'Kiểm tra Voucher Hội viên',
      failRoute: '/promotions?tab=memberVc',
    },
    {
      id: 'b5',
      stepNo: 5,
      phase: 'approve',
      title: 'Duyệt Điều chỉnh Điểm 4 mắt',
      subtitle: 'Kiểm soát đảo bút toán, hủy quyết toán RO & điều chỉnh điểm cần phê duyệt kép.',
      role: 'Kiểm soát',
      count: sum?.reqRegs,
      countLabel: 'hồ sơ',
      status: 'ok',
      to: '/transactions?tab=tx',
      passLabel: 'Bước 6 · Bù trừ Đại lý',
      passRoute: '/reports?id=biLiability',
      failLabel: 'Kiểm tra Tuổi điểm FIFO',
      failRoute: '/transactions?tab=fifo',
    },
    {
      id: 'b6',
      stepNo: 6,
      phase: 'finance',
      title: 'Bù trừ Chéo Đại lý & Công nợ Điểm',
      subtitle: 'Đối soát công nợ tích/tiêu điểm chéo giữa các Đại lý 3S & hỗ trợ HTV theo kỳ.',
      role: 'Kế toán',
      count: sum?.dealers,
      countLabel: 'đại lý 3S',
      status: 'ok',
      to: '/reports?id=biLiability',
    },
    {
      id: 'b7',
      stepNo: 7,
      phase: 'done',
      title: 'Tuổi điểm FIFO & Báo cáo Nghĩa vụ',
      subtitle: 'Theo dõi lô điểm sắp hết hạn FIFO, hạch toán nghĩa vụ điểm & xuất báo cáo BI.',
      role: 'Quản lý',
      count: sum ? fmtNum(sum.totalPointAvail) : undefined,
      countLabel: 'điểm khả dụng',
      status: 'ok',
      to: '/transactions?tab=fifo',
    },
  ]), [sum])

  const tiers = useMemo(() => (sum?.crdCardsApproved ? sum.byCardType : []).slice(0, 5).map((t) => ({ code: t.cardType, label: TIERS[t.cardType] || t.cardTypeName, value: t.count, points: t.pointAvail })), [sum])
  const items = useMemo(() => tiers.map((t) => ({ label: `Hạng ${t.label}`, note: `${fmtNum(t.value)} thẻ, ${fmtNum(Math.round(t.points))} điểm` })), [tiers])
  const flow = (sum?.pointsFlow || []).filter((f) => f.earned || f.redeemed)
  const top = Math.max(1, ...flow.flatMap((f) => [f.earned, f.redeemed]))

  useVinaPageExport({
    label: 'Tổng quan khách hàng thân thiết',
    onExcel: () => api.exportLoyaltyXlsx(),
    onPdf: () => api.exportLoyaltyPdf()
  }, [])

  return (
    <div className="ts" data-dash="san-khau">
      <section className="ts-stage">
        <VinaScene
          className="ts-scene"
          load={() => import('../scene/treasure.js')}
          data={tiers}
          items={items}
          onPick={(i) => tiers[i] && nav(`/crd-cards?rank=${encodeURIComponent(tiers[i].code)}`)}
          label="Rương điểm thưởng và thẻ của từng hạng"
        />
        <div className="ts-title">
          <Part {...part('sum')} height={120}>
            <h1><strong>{fmtNum(sum?.crdMembersApproved)}</strong>thành viên hoạt động</h1>
          </Part>
        </div>
        <div className="ts-side">
          {sum && <Link to="/crd-members"><strong>{fmtNum(sum.crdMembersPending)}</strong><span>hồ sơ chờ duyệt</span></Link>}
          {fifo && <Link to="/transactions?tab=fifo"><strong>{fmtNum(Math.round(fifo.expiring30DaysPoints))}</strong><span>điểm hết hạn trong 30 ngày</span></Link>}
          {failed.fifo && <Part {...part('fifo')} />}
        </div>
        <div className="ts-side right">
          {sum && <Link to="/transactions?tab=tx"><strong>{fmtNum(Math.round(sum.totalPointAvail))}</strong><span>điểm khách chưa dùng</span></Link>}
          {sum && <Link to="/promotions?tab=memberVc"><strong>{fmtNum(sum.vouchersActive)}</strong><span>phiếu quà còn hiệu lực</span></Link>}
        </div>
        {sum && !tiers.length && <p className="ts-empty">Chưa phát hành thẻ thành viên nào</p>}
      </section>

      <div className="ts-body">
        <div className="ts-pair">
          <section>
            <div className="ts-head"><h2>Điểm đến từ đâu</h2></div>
            <Part {...part('sum')} height={300}>
              {flow.length ? (
                <>
                  <dl className="ts-flow">
                    {flow.map((f) => (
                      <React.Fragment key={f.label}>
                        <dt>{f.label}</dt>
                        <dd>
                          {f.earned > 0 && <span title={`${f.label}: cộng ${fmtNum(f.earned)} điểm`}><i style={{ width: `${(f.earned / top) * 72}%` }} />{fmtNum(f.earned)}</span>}
                          {f.redeemed > 0 && <span className="out" title={`${f.label}: trừ ${fmtNum(f.redeemed)} điểm`}><i style={{ width: `${(f.redeemed / top) * 72}%` }} />{fmtNum(f.redeemed)}</span>}
                        </dd>
                      </React.Fragment>
                    ))}
                  </dl>
                  <p className="ts-key"><span>Điểm cộng</span><span>Điểm trừ</span></p>
                </>
              ) : <p className="ts-note">Chưa có giao dịch điểm nào.</p>}
            </Part>
          </section>
          <section>
            <div className="ts-head"><h2>Giao dịch vừa ghi</h2><Link className="ts-link" to="/transactions?tab=tx">Xem sổ điểm</Link></div>
            <Part {...part('sum')} height={420}>
              {sum?.recentTx?.length ? (
                <table className="ts-list">
                  <tbody>
                    {sum.recentTx.slice(0, 7).map((t) => (
                      <tr key={t.autoId}>
                        <td>{t.memberName || t.memberNo}<small>{TIERS[t.cardTypeUse] ? `Hạng ${TIERS[t.cardTypeUse]}` : t.cardNo}</small></td>
                        <td><StatusBadge value={t.dealPointType} /><small>{fmtDateTime(t.createDTimeUTC)}</small></td>
                        <td>{t.pointChTotal > 0 ? '+' : ''}{fmtNum(t.pointChTotal)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              ) : <p className="ts-note">Chưa có giao dịch nào.</p>}
            </Part>
          </section>
        </div>

      <VinaWorkflowMap
          title="Bản đồ Luồng Hội viên, Tích Điểm & Bù trừ Đại lý 7 Bước"
          subtitle="Từ Đăng ký & Cấp thẻ → Chính sách Ưu đãi → Tích điểm RO → Đổi E-Voucher → Duyệt 4 mắt → Bù trừ Đại lý → Tuổi điểm FIFO & BI."
          steps={workflowSteps}
          activeStepId={(sum?.crdMembersPending ?? 0) > 0 ? 'b1' : 'b3'}
          defaultCollapsed
          onSelectStep={(step) => (step?.route || step?.to) && nav(step.route || step.to)}
        />
      </div>
    </div>
  )
}
