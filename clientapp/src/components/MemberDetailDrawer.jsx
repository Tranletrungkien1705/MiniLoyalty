/**
 * MemberDetailDrawer.jsx — Hồ sơ Chi tiết Hội viên 9 Tab (Slide-Over Drawer).
 * Đồng bộ cấu trúc 9 tab nghiệp vụ:
 * 1. Hội viên | 2. Điểm | 3. Xét hạng | 4. Ưu đãi | 5. Lượt dịch vụ |
 * 6. Đại lý truy vấn | 7. Voucher | 8. Chiết khấu dịch vụ | 9. Lịch sử đổi TT
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { api, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Icon, WorkflowStepper } from './EnterprisePrimitives'
import { Flash, Modal, PickerField, PopupPickerModal, RankBadge, StatusBadge, getPropCI } from './UiKit'

const TABS = [
  { key: 'info', label: 'Hội viên', icon: 'users' },
  { key: 'points', label: 'Điểm', icon: 'award' },
  { key: 'rank', label: 'Xét hạng', icon: 'sparkles' },
  { key: 'promo', label: 'Ưu đãi', icon: 'gift' },
  { key: 'service', label: 'Lượt dịch vụ', icon: 'wrench' },
  { key: 'dealer', label: 'Đại lý truy vấn', icon: 'warehouse' },
  { key: 'voucher', label: 'Voucher', icon: 'ticket' },
  { key: 'discount', label: 'Chiết khấu dịch vụ', icon: 'finance' },
  { key: 'history', label: 'Lịch sử đổi TT', icon: 'history' },
]

const MEMBER_STEPS = ['Khởi tạo', 'Đại lý duyệt', 'HTV duyệt', 'Kích hoạt thẻ']
function memberStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH' || s === 'APPROVE') return 4
  if (s === 'APPROVE2') return 2
  if (s === 'APPROVE1') return 1
  return 0
}

const NEXT_RANK_MAP = { I: 'S', N: 'S', S: 'G', G: 'P', P: null }
const RANK_NAME = {
  I: 'Tiêu chuẩn (I)',
  N: 'Xe mới (N)',
  S: 'Bạc (S)',
  G: 'Vàng (G)',
  P: 'Bạch kim (P)',
}

function CollapsibleSection({ title, icon = 'info', defaultOpen = true, children }) {
  const [open, setOpen] = useState(defaultOpen)
  return (
    <div className={`sec-collapse ${open ? '' : 'closed'}`}>
      <button type="button" className="sec-collapse-head" onClick={() => setOpen(o => !o)} aria-expanded={open}>
        <span className="row" style={{ gap: 8 }}>
          <Icon name={icon} size={15} />
          <span>{title}</span>
        </span>
        <Icon name={open ? 'chevronUp' : 'chevronDown'} size={15} />
      </button>
      {open && <div className="sec-collapse-body">{children}</div>}
    </div>
  )
}

export default function MemberDetailDrawer({ member, initialTab = 'info', onClose, onChanged }) {
  const [activeTab, setActiveTab] = useState(initialTab)
  const [flashMsg, setFlashMsg] = useState(null)

  const [cardDetail, setCardDetail] = useState(null)
  const [policies, setPolicies] = useState([])
  const [loadingMain, setLoadingMain] = useState(false)

  // Dữ liệu từng tab
  const [pointsRows, setPointsRows] = useState([])
  const [pointsMode, setPointsMode] = useState('all') // all | rank | consume
  const [pointsFrom, setPointsFrom] = useState('')
  const [pointsTo, setPointsTo] = useState('')

  const [rankHistory, setRankHistory] = useState([])
  const [rankFrom, setRankFrom] = useState('')
  const [rankTo, setRankTo] = useState('')

  const [promoEligible, setPromoEligible] = useState([])
  const [promoHistory, setPromoHistory] = useState([])
  const [promoFrom, setPromoFrom] = useState('')
  const [promoTo, setPromoTo] = useState('')

  const [serviceTurns, setServiceTurns] = useState([])
  const [serviceFrom, setServiceFrom] = useState('')
  const [serviceTo, setServiceTo] = useState('')

  const [queryDealers, setQueryDealers] = useState([])

  const [vouchers, setVouchers] = useState([])
  const [voucherTxs, setVoucherTxs] = useState([])
  const [voucherMode, setVoucherMode] = useState('active') // active | gift | use
  const [vcFrom, setVcFrom] = useState('')
  const [vcTo, setVcTo] = useState('')

  const [discounts, setDiscounts] = useState([])
  const [discFrom, setDiscFrom] = useState('')
  const [discTo, setDiscTo] = useState('')

  const [changeHist, setChangeHist] = useState([])
  const [histFrom, setHistFrom] = useState('')
  const [histTo, setHistTo] = useState('')

  const [tabLoading, setTabLoading] = useState(false)

  // Modal thao tác nhanh trên header
  const [showException, setShowException] = useState(false)
  const [showBuyUsed, setShowBuyUsed] = useState(false)
  const [showEarn, setShowEarn] = useState(false)
  const [showRedeemPromo, setShowRedeemPromo] = useState(false)

  const memberNo = member?.memberNo || member?.MemberNo || ''
  const initialCardNo = member?.cc_CardNo || member?.cardNo || member?.CardNo || ''

  const notify = (ok, text) => {
    setFlashMsg({ ok, text })
    if (ok) setTimeout(() => setFlashMsg(null), 4500)
  }

  useEffect(() => {
    const onKey = (e) => {
      if (e.key === 'Escape' && !showException && !showBuyUsed && !showEarn && !showRedeemPromo) onClose?.()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose, showException, showBuyUsed, showEarn, showRedeemPromo])

  const loadHeaderAndSummary = async () => {
    if (!memberNo) return
    setLoadingMain(true)
    try {
      const [polRes, cardsRes] = await Promise.allSettled([
        api.rankPolicies(),
        api.crdCardsSearch({ MemberNo: memberNo, Ft_PageIndex: 0, Ft_PageSize: 10 })
      ])
      if (polRes.status === 'fulfilled') setPolicies(polRes.value?.items || [])

      let targetCardNo = initialCardNo
      const cardList = cardsRes.status === 'fulfilled' ? (cardsRes.value?.items || []) : []
      if (!targetCardNo && cardList.length > 0) {
        const active = cardList.find(c => String(c.cardStatus).toUpperCase() === 'APPROVE') || cardList[0]
        targetCardNo = active?.cardNo || ''
      }
      if (targetCardNo) {
        const det = await api.crdCardDetailMember(memberNo, targetCardNo)
        setCardDetail(det?.data?.crd_Card || cardList[0] || null)
      } else if (cardList.length > 0) {
        setCardDetail(cardList[0])
      } else {
        setCardDetail(null)
      }
    } catch (err) {
      // Giữ thông tin từ member row nếu chưa có thẻ
      console.warn('[VinaCore] Không thể tải chi tiết thẻ hội viên:', err?.message || err)
    } finally {
      setLoadingMain(false)
    }
  }

  // Tải đồng thời toàn bộ dữ liệu các tab để hiển thị badge đếm + chuyển tab tức thì
  const loadTabCountsAndAll = async () => {
    if (!memberNo) return
    setTabLoading(true)
    try {
      const [txR, rankR, promoR, promoDealsR, svcR, roR, dlR, vcR, vcTxR, discR, chgR] = await Promise.allSettled([
        api.crdTxSearch({ MemberNo: memberNo, Ft_PageIndex: 0, Ft_PageSize: 100 }),
        api.crdCardRankForMember({ MemberNo: memberNo }),
        api.dealUsePromoForMember({ MemberNo: memberNo }),
        api.dealUsePromoDeals({ MemberNo: memberNo }),
        api.crdTxServiceTurn({ MemberNo: memberNo }),
        api.dealSerRoSearch({ MemberNo: memberNo }),
        api.mapQueryDealerMember({ MemberNo: memberNo }),
        api.memberVoucherList({ MemberNo: memberNo }),
        api.memberVoucherTxSearch({ MemberNo: memberNo }),
        api.memberDiscountTxSearch({ MemberNo: memberNo }),
        api.memberChangeHistory({ MemberNo: memberNo }),
      ])

      if (txR.status === 'fulfilled') setPointsRows(txR.value?.items || [])
      if (rankR.status === 'fulfilled') {
        const d = rankR.value?.data || rankR.value || {}
        const ranks = d.lst_Crd_CardRank || []
        const befores = d.lst_Crd_CardBefore || []
        const afters = d.lst_Crd_CardAfter || []
        const beforeMap = new Map(befores.map(b => [b.cardRankNo, b]))
        const afterMap = new Map(afters.map(a => [a.cardRankNo, a]))
        const merged = ranks.map(r => {
          const b = beforeMap.get(r.cardRankNo) || {}
          const a = afterMap.get(r.cardRankNo) || {}
          return {
            cardRankNo: r.cardRankNo,
            cardNoPrev: b.cardNo || a.cardNoPrev || '—',
            cardTypeUsePrev: b.cardTypeUse || r.cardTypeUseBefore || a.cardTypeUsePrev || '—',
            cardTypeInitPrev: b.cardTypeInit || r.cardTypeInitBefore || a.cardTypeInitPrev || '—',
            pointCardRankPrev: b.pointCardRank ?? a.pointCardRankPrev ?? 0,
            qtyVisitPrev: b.qtyVisitAvail ?? a.qtyVisitTotalPrev ?? 0,
            createDTimeUTC: r.createDTimeUTC || a.createDTimeUTC,
            rankActionType: r.rankActionType,
            cardNo: a.cardNo || r.cardNo,
            cardTypeUse: a.cardTypeUse || r.cardTypeUseAfter,
            cardTypeInit: a.cardTypeInit || r.cardTypeInitAfter,
            createBy: r.createBy || a.createBy,
            totalAmountPeriod: a.totalAmountPeriod ?? r.totalAmountPeriod ?? 0,
            pointCardRank: r.pointCardRank ?? a.pointCardRank ?? 0,
          }
        })
        setRankHistory(merged)
      }
      if (promoR.status === 'fulfilled') {
        const d = promoR.value?.data || promoR.value || {}
        setPromoEligible(d.lst_Crd_DealUsePromotionDtl || [])
        const txHist = d.lst_Crd_CardTransaction || []
        const deals = promoDealsR.status === 'fulfilled' ? (promoDealsR.value?.data?.dataList || []) : []
        if (txHist.length > 0) setPromoHistory(txHist)
        else setPromoHistory(deals)
      }
      if (svcR.status === 'fulfilled' || roR.status === 'fulfilled') {
        const turns = svcR.status === 'fulfilled' ? (svcR.value?.items || []) : []
        if (turns.length > 0) {
          setServiceTurns(turns)
        } else if (roR.status === 'fulfilled') {
          const ros = roR.value?.data?.lst_Crd_DealSerRO || []
          setServiceTurns(ros.map(ro => ({
            refNo: ro.dealSerRONo,
            createDTimeUTC: ro.createDTimeUTC,
            cardNo: ro.cardNo,
            cardTypeUse: ro.cardType,
            dlCode: ro.dlCode,
            rO_TotalAmount: ro.totalAmountRO,
            rO_PointTotal: ro.pointTotal,
            qtyVisitChTotal: 1,
          })))
        }
      }
      if (dlR.status === 'fulfilled') setQueryDealers(dlR.value?.items || [])
      if (vcR.status === 'fulfilled') setVouchers(vcR.value?.items || [])
      if (vcTxR.status === 'fulfilled') setVoucherTxs(vcTxR.value?.items || [])
      if (discR.status === 'fulfilled') setDiscounts(discR.value?.items || [])
      if (chgR.status === 'fulfilled') {
        const d = chgR.value?.data || chgR.value || {}
        setChangeHist(d.lst_Crd_MemberChangeInfoDtl || d.lst_Crd_MemberChangeInfo || [])
      }
    } finally {
      setTabLoading(false)
    }
  }

  useEffect(() => {
    loadHeaderAndSummary()
    loadTabCountsAndAll()
  }, [memberNo])

  // Tính thông số progress bar tăng hạng
  const rankProgress = useMemo(() => {
    const curRank = String(cardDetail?.cardTypeUse || member?.cardTypeUse || 'I').toUpperCase()
    const nextRank = NEXT_RANK_MAP[curRank] || null
    const curPol = policies.find(p => String(p.cardType).toUpperCase() === curRank)

    const curPointRank = Number(cardDetail?.pointCardRank ?? member?.pointCardRank ?? 0)
    const curRev = curPointRank * 1000
    const revMiss = Number(cardDetail?.revenueMiss ?? 0)
    const targetPointUp = Number(curPol?.pointUpBegin || 0)
    const targetRev = targetPointUp > 0 ? targetPointUp * 1000 : curRev + revMiss
    const revPct = !nextRank ? 100 : (targetRev > 0 ? Math.min(100, Math.round((curRev / targetRev) * 100)) : 0)

    const curVisits = Number(cardDetail?.qtyVisitAvail ?? member?.qtyVisitAvail ?? 0)
    const visitMiss = Number(cardDetail?.qtyVisitMiss ?? 0)
    const targetVisits = Number(curPol?.qtyVisitUpBegin || 0) || (curVisits + visitMiss)
    const visitPct = !nextRank ? 100 : (targetVisits > 0 ? Math.min(100, Math.round((curVisits / targetVisits) * 100)) : 0)

    return { curRank, nextRank, curRev, revMiss, targetRev, revPct, curVisits, visitMiss, targetVisits, visitPct }
  }, [cardDetail, member, policies])

  // Lọc cục bộ mượt mà + gọi lại server nếu cần theo ngày
  const filteredPoints = useMemo(() => {
    return pointsRows.filter(t => {
      if (pointsMode === 'rank' && !['POINTINCREASE', 'SALES', 'INTRODUCTION', 'BIRTHDAY'].includes(String(t.dealPointType).toUpperCase())) return false
      if (pointsMode === 'consume' && String(t.dealPointType).toUpperCase() !== 'POINTUSE') return false
      const dt = String(t.createDTimeUTC || '').slice(0, 10)
      if (pointsFrom && dt && dt < pointsFrom) return false
      if (pointsTo && dt && dt > pointsTo) return false
      return true
    })
  }, [pointsRows, pointsMode, pointsFrom, pointsTo])

  const filteredRanks = useMemo(() => {
    return rankHistory.filter(r => {
      const dt = String(r.createDTimeUTC || '').slice(0, 10)
      if (rankFrom && dt && dt < rankFrom) return false
      if (rankTo && dt && dt > rankTo) return false
      return true
    })
  }, [rankHistory, rankFrom, rankTo])

  const filteredPromoHist = useMemo(() => {
    return promoHistory.filter(x => {
      const dt = String(x.usePrmDTime || x.createDTimeUTC || '').slice(0, 10)
      if (promoFrom && dt && dt < promoFrom) return false
      if (promoTo && dt && dt > promoTo) return false
      return true
    })
  }, [promoHistory, promoFrom, promoTo])

  const filteredServices = useMemo(() => {
    return serviceTurns.filter(s => {
      const dt = String(s.createDTimeUTC || s.rO_CreateDTimeUTC || '').slice(0, 10)
      if (serviceFrom && dt && dt < serviceFrom) return false
      if (serviceTo && dt && dt > serviceTo) return false
      return true
    })
  }, [serviceTurns, serviceFrom, serviceTo])

  const filteredVoucherTxs = useMemo(() => {
    return voucherTxs.filter(t => {
      const typ = String(t.dealPointType || '').toUpperCase()
      if (voucherMode === 'gift' && typ === 'VOUCHERSD') return false
      if (voucherMode === 'use' && typ !== 'VOUCHERSD') return false
      const dt = String(t.createDate || t.createDTimeUTC || '').slice(0, 10)
      if (vcFrom && dt && dt < vcFrom) return false
      if (vcTo && dt && dt > vcTo) return false
      return true
    })
  }, [voucherTxs, voucherMode, vcFrom, vcTo])

  const filteredDiscounts = useMemo(() => {
    return discounts.filter(d => {
      const dt = String(d.createDate || d.createDTimeUTC || '').slice(0, 10)
      if (discFrom && dt && dt < discFrom) return false
      if (discTo && dt && dt > discTo) return false
      return true
    })
  }, [discounts, discFrom, discTo])

  const filteredHistory = useMemo(() => {
    return changeHist.filter(h => {
      const dt = String(h.finishDTimeUTC || h.createDTimeUTC || '').slice(0, 10)
      if (histFrom && dt && dt < histFrom) return false
      if (histTo && dt && dt > histTo) return false
      return true
    })
  }, [changeHist, histFrom, histTo])

  const downOnDrawerBackdrop = useRef(false)
  if (!member) return null

  const cardNo = cardDetail?.cardNo || member.cc_CardNo || `${memberNo}-01`
  const cardStatus = cardDetail?.cardStatus || member.cardStatus || member.regisStatus
  const rankUse = cardDetail?.cardTypeUse || member.cardTypeUse
  const rankInit = cardDetail?.cardTypeInit || member.cardTypeInit || rankUse
  const pointAvail = cardDetail?.pointAvail ?? member.pointAvail ?? 0
  const pointCardRank = cardDetail?.pointCardRank ?? member.pointCardRank ?? 0
  const qtyVisitAvail = cardDetail?.qtyVisitAvail ?? member.qtyVisitAvail ?? 0
  const effEnd = cardDetail?.effDateEnd || member.effDateEnd

  const tabCounts = {
    points: pointsRows.length,
    rank: rankHistory.length,
    promo: promoEligible.length + promoHistory.length,
    service: serviceTurns.length,
    dealer: queryDealers.length,
    voucher: vouchers.length + voucherTxs.length,
    discount: discounts.length,
    history: changeHist.length,
  }

  return (
    <div
      className="drawer-bg"
      onMouseDown={e => { downOnDrawerBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnDrawerBackdrop.current && e.target === e.currentTarget) onClose?.()
        downOnDrawerBackdrop.current = false
      }}
      role="dialog"
      aria-modal="true"
      aria-label={`Chi tiết hội viên ${memberNo}`}
    >
      <div className="drawer-panel" onClick={e => e.stopPropagation()} id="member-detail-drawer" data-ready={!loadingMain && !tabLoading ? '1' : '0'}>
        {/* Sticky Top Header + Context Strip + 9 Tabs */}
        <div className="drawer-sticky-top">
          <div className="drawer-head">
            <div className="drawer-crumb">
              <span>Quản lý thông tin hội viên</span>
              <span>›</span>
              <strong>Thông tin chi tiết — {member.memberName}</strong>
              <span className="pill mono">{memberNo}</span>
            </div>
            <div className="row no-print" style={{ gap: 8 }}>
              <button
                type="button"
                id="btn-member-request-exception"
                className="btn ghost sm"
                disabled={!cardDetail || String(cardStatus).toUpperCase() !== 'APPROVE'}
                onClick={() => setShowException(true)}
                title="Gửi yêu cầu đặc cách nâng hạng hội viên"
              >
                <Icon name="sparkles" size={14} /> YC đặc cách hội viên
              </button>
              <button
                type="button"
                id="btn-member-buy-used"
                className="btn ghost sm"
                onClick={() => setShowBuyUsed(true)}
                title="Chuyển chủ sở hữu khi mua xe đã qua sử dụng"
              >
                <Icon name="car" size={14} /> Mua xe đã qua sử dụng
              </button>
              <button
                type="button"
                id="btn-member-quick-earn"
                className="btn sm"
                disabled={!cardDetail || String(cardStatus).toUpperCase() !== 'APPROVE'}
                onClick={() => setShowEarn(true)}
              >
                <Icon name="award" size={14} /> Tích điểm nhanh
              </button>
              <button
                type="button"
                id="btn-member-redeem-promo"
                className="btn info sm"
                disabled={!cardDetail || String(cardStatus).toUpperCase() !== 'APPROVE'}
                onClick={() => setShowRedeemPromo(true)}
              >
                <Icon name="gift" size={14} /> Đổi ưu đãi
              </button>
              <button type="button" className="btn ghost sm" onClick={() => api.exportMemberCardPdf(memberNo).catch(e => notify(false, e.message))}>
                <Icon name="printer" size={14} /> In / Tải PDF Sao kê
              </button>
              <button type="button" className="btn ghost sm" onClick={() => window.print()}>
                <Icon name="printer" size={14} /> In thẻ
              </button>
              <button type="button" id="btn-close-member-drawer" className="btn gray sm" onClick={onClose}>
                <Icon name="close" size={14} /> Đóng
              </button>
            </div>
          </div>

          <div className="drawer-context-strip">
            <div className="drawer-ctx-fields">
              <div className="drawer-ctx-chip">
                <span className="lbl">Mã hội viên</span>
                <span className="val mono">{memberNo}</span>
              </div>
              <div className="drawer-ctx-chip">
                <span className="lbl">Biển số xe</span>
                <span className="val mono">{member.carNo || '—'}</span>
              </div>
              <div className="drawer-ctx-chip">
                <span className="lbl">Trạng thái hội viên</span>
                <StatusBadge value={member.memberStatus} />
              </div>
              <div className="drawer-ctx-chip">
                <span className="lbl">Trạng thái kỳ thẻ</span>
                <StatusBadge value={cardStatus} />
              </div>
              <div className="drawer-ctx-chip">
                <span className="lbl">Hạng sử dụng</span>
                <RankBadge rank={rankUse} />
              </div>
              <div className="drawer-ctx-chip">
                <span className="lbl">Hạng thực</span>
                <RankBadge rank={rankInit} />
              </div>
            </div>
            <div className="muted mono" style={{ fontSize: 12 }}>
              Kỳ thẻ: <b>{cardNo}</b> · Hết hạn: <b>{fmtDate(effEnd)}</b>
            </div>
          </div>

          <div className="drawer-tabs" role="tablist" aria-label="9 phân mục chi tiết hội viên">
            {TABS.map(t => (
              <button
                key={t.key}
                id={`member-tab-${t.key}`}
                type="button"
                role="tab"
                aria-selected={activeTab === t.key}
                className={`drawer-tab ${activeTab === t.key ? 'active' : ''}`}
                onClick={() => setActiveTab(t.key)}
              >
                <Icon name={t.icon} size={14} />
                <span>{t.label}</span>
                {tabCounts[t.key] !== undefined && (
                  <span className="drawer-tab-count tnum">{tabCounts[t.key]}</span>
                )}
              </button>
            ))}
          </div>
        </div>

        {/* Nội dung 9 Tab */}
        <div className="drawer-body">
          <Flash msg={flashMsg} onClose={() => setFlashMsg(null)} />

          {/* TAB 1: HỘI VIÊN */}
          {activeTab === 'info' && (
            <div>
              <WorkflowStepper steps={MEMBER_STEPS} currentIdx={memberStepIndex(member.regisStatus)} />

              <div className="print-card-preview">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 14, flexWrap: 'wrap' }}>
                  <div>
                    <div style={{ fontSize: 11, textTransform: 'uppercase', letterSpacing: 1.2, color: '#fde68a', fontWeight: 700 }}>
                      VinaCore Membership Loyalty Card
                    </div>
                    <div style={{ fontSize: 21, fontWeight: 800, marginTop: 4 }}>{member.memberName}</div>
                    <div className="mono" style={{ fontSize: 13.5, color: '#fef3c7', marginTop: 3 }}>
                      Mã HV: {memberNo} · Mã kỳ xét hạng: {cardNo}
                    </div>
                    <div style={{ fontSize: 12, color: '#d1fae5', marginTop: 4 }}>
                      Biển số: {member.carNo || '—'} · Số khung: {member.vin || '—'} · Đại lý ĐK: {member.dlCodeRegis || '—'}
                    </div>
                  </div>
                  <div style={{ textAlign: 'right' }}>
                    <RankBadge rank={rankUse} />
                    <div style={{ fontSize: 24, fontWeight: 800, marginTop: 6 }} className="tnum">
                      {fmtNum(pointAvail)} <span style={{ fontSize: 12, fontWeight: 500 }}>điểm khả dụng</span>
                    </div>
                    <div style={{ fontSize: 12, color: '#d1fae5' }}>
                      Điểm XH kỳ: {fmtNum(pointCardRank)} · Lượt DV kỳ: {fmtNum(qtyVisitAvail)}
                    </div>
                  </div>
                </div>
              </div>

              {/* Progress Bars nâng hạng */}
              <div className="rank-progress-grid">
                <div className="rank-progress-card">
                  <div className="rank-progress-top">
                    <span className="rank-progress-title">
                      Doanh thu còn thiếu tăng hạng {rankProgress.nextRank ? `(lên ${RANK_NAME[rankProgress.nextRank]})` : '(Hạng tối đa)'}
                    </span>
                    <span className="rank-progress-pct">{rankProgress.revPct}%</span>
                  </div>
                  <div className="rank-progress-track" role="progressbar" aria-valuenow={rankProgress.revPct} aria-valuemin={0} aria-valuemax={100}>
                    <div className="rank-progress-fill" style={{ width: `${rankProgress.revPct}%` }} />
                  </div>
                  <div className="rank-progress-meta">
                    <span>Đã tích kỳ: <b className="tnum">{fmtMoney(rankProgress.curRev)}</b></span>
                    <span>
                      {rankProgress.nextRank
                        ? <>Còn thiếu: <b className="tnum" style={{ color: 'var(--brand)' }}>{fmtMoney(rankProgress.revMiss)}</b></>
                        : <b style={{ color: 'var(--ok)' }}>Đã đạt hạng cao nhất</b>}
                    </span>
                  </div>
                </div>

                <div className="rank-progress-card">
                  <div className="rank-progress-top">
                    <span className="rank-progress-title">
                      Lượt dịch vụ còn thiếu tăng hạng {rankProgress.nextRank ? `(lên ${RANK_NAME[rankProgress.nextRank]})` : '(Hạng tối đa)'}
                    </span>
                    <span className="rank-progress-pct" style={{ color: '#b45309' }}>{rankProgress.visitPct}%</span>
                  </div>
                  <div className="rank-progress-track" role="progressbar" aria-valuenow={rankProgress.visitPct} aria-valuemin={0} aria-valuemax={100}>
                    <div className="rank-progress-fill amber" style={{ width: `${rankProgress.visitPct}%` }} />
                  </div>
                  <div className="rank-progress-meta">
                    <span>Lượt DV trong kỳ: <b className="tnum">{fmtNum(rankProgress.curVisits)}</b> / {fmtNum(rankProgress.targetVisits)} lượt</span>
                    <span>
                      {rankProgress.nextRank
                        ? <>Còn thiếu: <b className="tnum" style={{ color: '#b45309' }}>{fmtNum(rankProgress.visitMiss)} lượt</b></>
                        : <b style={{ color: 'var(--ok)' }}>Đủ tiêu chuẩn cao nhất</b>}
                    </span>
                  </div>
                </div>
              </div>

              {/* KPI Kỳ thẻ hiện tại (12 chỉ số chuẩn nghiệp vụ) */}
              <div className="kpi-mini-grid">
                <div className="kpi-mini"><div className="k">Mã hội viên</div><div className="v mono">{memberNo}</div></div>
                <div className="kpi-mini"><div className="k">Mã kỳ xét hạng</div><div className="v mono">{cardNo}</div></div>
                <div className="kpi-mini"><div className="k">Ngày hết hạn kỳ thẻ</div><div className="v mono">{fmtDate(effEnd)}</div></div>
                <div className="kpi-mini"><div className="k">Doanh thu xét hạng kỳ</div><div className="v">{fmtMoney(cardDetail?.totalAmountPeriod ?? member.amountCardRank ?? rankProgress.curRev)}</div></div>
                <div className="kpi-mini"><div className="k">Doanh thu còn thiếu tăng hạng</div><div className="v" style={{ color: 'var(--brand)' }}>{fmtMoney(rankProgress.revMiss)}</div></div>
                <div className="kpi-mini"><div className="k">Điểm tiêu dùng còn lại (lũy kế)</div><div className="v" style={{ color: 'var(--ok)' }}>{fmtNum(pointAvail)}</div></div>
                <div className="kpi-mini"><div className="k">Điểm tiêu dùng hết hạn (lũy kế)</div><div className="v">{fmtNum(member.pointEnd ?? 0)}</div></div>
                <div className="kpi-mini"><div className="k">Điểm tiêu dùng T.kỳ hiện tại</div><div className="v">{fmtNum(cardDetail?.pointUse ?? 0)}</div></div>
                <div className="kpi-mini"><div className="k">Điểm xét hạng T.kỳ hiện tại</div><div className="v">{fmtNum(pointCardRank)}</div></div>
                <div className="kpi-mini"><div className="k">Lượt DV trong kỳ hiện tại</div><div className="v">{fmtNum(qtyVisitAvail)}</div></div>
                <div className="kpi-mini"><div className="k">Lượt DV còn thiếu tăng hạng</div><div className="v" style={{ color: '#b45309' }}>{fmtNum(rankProgress.visitMiss)}</div></div>
                <div className="kpi-mini"><div className="k">Điểm tích lũy trong kỳ</div><div className="v">{fmtNum(cardDetail?.pointAccumulated ?? member.pointTotal ?? 0)}</div></div>
              </div>

              {loadingMain && <div className="muted" style={{ marginBottom: 10 }}>Đang đồng bộ chỉ số kỳ thẻ...</div>}

              <CollapsibleSection title="Thông tin hội viên" icon="users" defaultOpen>
                <div className="dl" style={{ marginBottom: 0 }}>
                  <div className="dl-item"><span className="k">Họ và tên</span><span className="v">{member.memberName || '—'}</span></div>
                  <div className="dl-item"><span className="k">Điện thoại</span><span className="v mono">{member.phoneNo || '—'}</span></div>
                  <div className="dl-item"><span className="k">Giới tính</span><span className="v">{member.memberGender === 'F' ? 'Nữ' : member.memberGender === 'M' ? 'Nam' : (member.memberGender || '—')}</span></div>
                  <div className="dl-item"><span className="k">Ngày sinh</span><span className="v mono">{fmtDate(member.dateOfBirth)}</span></div>
                  <div className="dl-item"><span className="k">CMT / CCCD</span><span className="v mono">{member.idCardNo || '—'}</span></div>
                  <div className="dl-item"><span className="k">Tỉnh / TP</span><span className="v">{member.provinceCode || '—'}</span></div>
                  <div className="dl-item"><span className="k">Quận / Huyện</span><span className="v">{member.districtCode || '—'}</span></div>
                  <div className="dl-item"><span className="k">Địa chỉ</span><span className="v">{member.memAddress || '—'}</span></div>
                  <div className="dl-item"><span className="k">Hình thức mua xe</span><span className="v">{member.purchaseType || '—'}</span></div>
                  <div className="dl-item"><span className="k">Đại lý đăng ký</span><span className="v">{member.dlCodeRegis} {member.mdcp_DLCPName ? `— ${member.mdcp_DLCPName}` : ''}</span></div>
                  <div className="dl-item"><span className="k">Nguồn mở thẻ</span><span className="v">{member.sourceRegisType === 'ON' ? 'Online' : 'Tại đại lý (Offline)'}</span></div>
                  <div className="dl-item"><span className="k">Ngày kích hoạt HV</span><span className="v mono">{fmtDate(member.memberActiveDate)}</span></div>
                </div>
              </CollapsibleSection>

              <CollapsibleSection title="Thông tin xe" icon="car" defaultOpen>
                <div className="dl" style={{ marginBottom: 0 }}>
                  <div className="dl-item"><span className="k">Biển số xe</span><span className="v mono">{member.carNo || '—'}</span></div>
                  <div className="dl-item"><span className="k">Số khung (VIN)</span><span className="v mono">{member.vin || '—'}</span></div>
                  <div className="dl-item"><span className="k">Hiệu xe</span><span className="v">{member.tradeMarkCode || 'VINACORE'}</span></div>
                  <div className="dl-item"><span className="k">Model</span><span className="v">{member.modelName || member.modelCode || '—'}</span></div>
                  <div className="dl-item"><span className="k">Ngày hết hạn bảo hành</span><span className="v mono">{fmtDate(member.warrantyExpiryDate)}</span></div>
                  <div className="dl-item"><span className="k">Ngày hóa đơn</span><span className="v mono">{fmtDate(member.invoiceDate)}</span></div>
                </div>
              </CollapsibleSection>
            </div>
          )}

          {/* TAB 2: ĐIỂM */}
          {activeTab === 'points' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Lịch sử tích Điểm xét hạng - tiêu dùng</h3>
                  <div className="muted">Theo dõi giao dịch phát sinh điểm xét hạng và điểm tiêu dùng theo kỳ thẻ</div>
                </div>
                <button type="button" className="btn sm" onClick={() => setShowEarn(true)}>+ Tích điểm nhanh</button>
              </div>
              <div className="filter-bar">
                <div className="f-item"><label>Ngày thực hiện từ</label><input type="date" value={pointsFrom} onChange={e => setPointsFrom(e.target.value)} /></div>
                <div className="f-item"><label>Đến ngày</label><input type="date" value={pointsTo} onChange={e => setPointsTo(e.target.value)} /></div>
                <div className="f-item" style={{ minWidth: 260 }}>
                  <label>Nhóm điểm</label>
                  <div className="row" style={{ gap: 12, paddingTop: 6 }}>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0 }}>
                      <input type="radio" name="pt-mode" checked={pointsMode === 'all'} onChange={() => setPointsMode('all')} /> Tất cả
                    </label>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0 }}>
                      <input type="radio" name="pt-mode" checked={pointsMode === 'rank'} onChange={() => setPointsMode('rank')} /> Điểm xét hạng
                    </label>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0 }}>
                      <input type="radio" name="pt-mode" checked={pointsMode === 'consume'} onChange={() => setPointsMode('consume')} /> Điểm tiêu dùng
                    </label>
                  </div>
                </div>
                <button type="button" className="btn gray sm" onClick={() => { setPointsFrom(''); setPointsTo(''); setPointsMode('all') }}>Đặt lại</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th><th>Mã giao dịch</th><th>Mã kỳ xét hạng</th><th>Hạng sử dụng</th>
                      <th>Ngày thực hiện</th><th>Loại GD</th><th className="right">Điểm biến động</th>
                      <th>Người thực hiện</th><th>Đại lý giao dịch</th><th className="right">Doanh thu xét hạng</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredPoints.map((t, i) => (
                      <tr key={t.autoId || t.refNo || i}>
                        <td>{i + 1}</td>
                        <td className="mono"><b>{t.refNo}</b></td>
                        <td className="mono">{t.cardNo}</td>
                        <td><RankBadge rank={t.cardTypeUse} /></td>
                        <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(t.createDTimeUTC)}</td>
                        <td><StatusBadge value={t.dealPointType} /></td>
                        <td className="right tnum" style={{ fontWeight: 700, color: (t.pointChTotal || 0) >= 0 ? 'var(--ok)' : 'var(--err)' }}>
                          {(t.pointChTotal || 0) >= 0 ? '+' : ''}{fmtNum(t.pointChTotal)}
                        </td>
                        <td>{t.createBy || '—'}</td>
                        <td className="mono">{t.dlCode || '—'}</td>
                        <td className="right tnum">{fmtMoney(t.amountChTotal)}</td>
                      </tr>
                    ))}
                    {filteredPoints.length === 0 && (
                      <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chưa có lịch sử giao dịch điểm phù hợp.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* TAB 3: XÉT HẠNG */}
          {activeTab === 'rank' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Lịch sử xét Hạng sử dụng</h3>
                  <div className="muted">Đối chiếu thông số kỳ xét hạng cũ và kết quả nâng / giữ / hạ hạng mới</div>
                </div>
              </div>
              <div className="filter-bar">
                <div className="f-item"><label>Từ ngày xét hạng</label><input type="date" value={rankFrom} onChange={e => setRankFrom(e.target.value)} /></div>
                <div className="f-item"><label>Đến ngày</label><input type="date" value={rankTo} onChange={e => setRankTo(e.target.value)} /></div>
                <button type="button" className="btn gray sm" onClick={() => { setRankFrom(''); setRankTo('') }}>Đặt lại</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th><th>Mã kỳ cũ</th><th>Hạng SD cũ</th><th>Hạng thực cũ</th>
                      <th className="right">Điểm XH kỳ cũ</th><th className="right">Lượt DV kỳ cũ</th>
                      <th>Ngày thực hiện</th><th>Loại xét hạng mới</th><th>Mã kỳ mới</th>
                      <th>Hạng SD</th><th>Hạng thực</th><th>Người thực hiện</th><th className="right">Doanh thu XH</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredRanks.map((r, i) => (
                      <tr key={r.cardRankNo + '_' + i}>
                        <td>{i + 1}</td>
                        <td className="mono">{r.cardNoPrev}</td>
                        <td><RankBadge rank={r.cardTypeUsePrev} /></td>
                        <td><RankBadge rank={r.cardTypeInitPrev} /></td>
                        <td className="right tnum">{fmtNum(r.pointCardRankPrev)}</td>
                        <td className="right tnum">{fmtNum(r.qtyVisitPrev)}</td>
                        <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(r.createDTimeUTC)}</td>
                        <td><span className="pill">{r.rankActionType || '—'}</span></td>
                        <td className="mono"><b>{r.cardNo}</b></td>
                        <td><RankBadge rank={r.cardTypeUse} /></td>
                        <td><RankBadge rank={r.cardTypeInit} /></td>
                        <td>{r.createBy || '—'}</td>
                        <td className="right tnum">{fmtMoney(r.totalAmountPeriod || (r.pointCardRank || 0) * 1000)}</td>
                      </tr>
                    ))}
                    {filteredRanks.length === 0 && (
                      <tr><td colSpan={13} className="center muted" style={{ padding: 20 }}>Chưa có lịch sử xét hạng cho hội viên này.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* TAB 4: ƯU ĐÃI */}
          {activeTab === 'promo' && (
            <div>
              <div className="card">
                <div className="card-header">
                  <div>
                    <h3 className="card-title">Ưu đãi hiện tại ({promoEligible.length})</h3>
                    <div className="muted">Các chương trình ưu đãi hội viên còn lượt sử dụng trong kỳ thẻ hiện tại</div>
                  </div>
                  <button
                    type="button"
                    className="btn sm"
                    disabled={promoEligible.length === 0}
                    onClick={() => setShowRedeemPromo(true)}
                  >
                    Ghi nhận sử dụng ưu đãi
                  </button>
                </div>
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>STT</th><th>Mã CT Ưu đãi</th><th>Tên chương trình</th><th>Mô tả</th>
                        <th className="right">SL ưu đãi</th><th className="right">SL đã dùng</th>
                        <th className="right">SL còn lại</th><th>ĐVT</th><th>Đại lý áp dụng</th>
                      </tr>
                    </thead>
                    <tbody>
                      {promoEligible.map((p, i) => (
                        <tr key={p.prProgramCode || i}>
                          <td>{i + 1}</td>
                          <td className="mono"><b>{p.prProgramCode}</b></td>
                          <td><b>{p.prProgramName}</b></td>
                          <td className="muted">{p.remark || '—'}</td>
                          <td className="right tnum">{fmtNum(p.qtyPr)}</td>
                          <td className="right tnum">{fmtNum(p.qtyPrUsed)}</td>
                          <td className="right tnum" style={{ fontWeight: 700, color: 'var(--ok)' }}>{fmtNum(p.qtyRemain)}</td>
                          <td>{p.unit || 'Lần'}</td>
                          <td>{p.listDealer || 'Tất cả'}</td>
                        </tr>
                      ))}
                      {promoEligible.length === 0 && (
                        <tr><td colSpan={9} className="center muted" style={{ padding: 18 }}>Không còn ưu đãi khả dụng trong kỳ hiện tại.</td></tr>
                      )}
                    </tbody>
                  </table>
                </div>
              </div>

              <div className="card" style={{ marginBottom: 0 }}>
                <div className="card-header">
                  <div>
                    <h3 className="card-title">Lịch sử sử dụng ưu đãi ({filteredPromoHist.length})</h3>
                  </div>
                </div>
                <div className="filter-bar">
                  <div className="f-item"><label>Thời gian sử dụng từ</label><input type="date" value={promoFrom} onChange={e => setPromoFrom(e.target.value)} /></div>
                  <div className="f-item"><label>Đến ngày</label><input type="date" value={promoTo} onChange={e => setPromoTo(e.target.value)} /></div>
                  <button type="button" className="btn gray sm" onClick={() => { setPromoFrom(''); setPromoTo('') }}>Đặt lại</button>
                </div>
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>Mã giao dịch</th><th>Mã kỳ xét hạng</th><th>Hạng sử dụng</th><th>Mô tả / Chương trình</th>
                        <th className="right">SL đã sử dụng</th><th>Thời gian sử dụng</th><th>Mã CT Ưu đãi</th><th>Đại lý giao dịch</th>
                      </tr>
                    </thead>
                    <tbody>
                      {filteredPromoHist.map((h, i) => (
                        <tr key={(h.refNo || h.dealUsePrmNo || i) + '_' + i}>
                          <td className="mono"><b>{h.refNo || h.dealUsePrmNo}</b></td>
                          <td className="mono">{h.cardNo}</td>
                          <td><RankBadge rank={h.cardTypeUse || h.cardType || rankUse} /></td>
                          <td>{h.prProgramName || h.functionRemark || h.remark || '—'}</td>
                          <td className="right tnum">{fmtNum(h.qtyPrChTotal || h.qtyPrUsed || 1)}</td>
                          <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(h.usePrmDTime || h.createDTimeUTC)}</td>
                          <td className="mono">{h.prProgramCode || (h.details?.[0]?.prProgramCode) || '—'}</td>
                          <td className="mono">{h.dlCode || h.dlcpCode || '—'}</td>
                        </tr>
                      ))}
                      {filteredPromoHist.length === 0 && (
                        <tr><td colSpan={8} className="center muted" style={{ padding: 18 }}>Chưa có lịch sử sử dụng ưu đãi.</td></tr>
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>
          )}

          {/* TAB 5: LƯỢT DỊCH VỤ */}
          {activeTab === 'service' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Lượt dịch vụ tại Xưởng 3S</h3>
                  <div className="muted">Lịch sử lệnh sửa chữa (RO) và lượt dịch vụ được ghi nhận vào kỳ thẻ</div>
                </div>
              </div>
              <div className="filter-bar">
                <div className="f-item"><label>Từ ngày</label><input type="date" value={serviceFrom} onChange={e => setServiceFrom(e.target.value)} /></div>
                <div className="f-item"><label>Đến ngày</label><input type="date" value={serviceTo} onChange={e => setServiceTo(e.target.value)} /></div>
                <button type="button" className="btn gray sm" onClick={() => { setServiceFrom(''); setServiceTo('') }}>Đặt lại</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th><th>Mã giao dịch / Số RO</th><th>Thời gian sử dụng</th>
                      <th>Mã kỳ xét hạng</th><th>Hạng sử dụng</th><th className="right">Tổng tiền RO</th>
                      <th className="right">Điểm tích</th><th>Đại lý giao dịch</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredServices.map((s, i) => (
                      <tr key={(s.refNo || i) + '_' + i}>
                        <td>{i + 1}</td>
                        <td className="mono"><b>{s.refNo}</b></td>
                        <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(s.rO_CreateDTimeUTC || s.createDTimeUTC)}</td>
                        <td className="mono">{s.cardNo}</td>
                        <td><RankBadge rank={s.cardTypeUse} /></td>
                        <td className="right tnum">{fmtMoney(s.rO_TotalAmount ?? s.rO_Amount ?? 0)}</td>
                        <td className="right tnum" style={{ fontWeight: 700, color: 'var(--ok)' }}>+{fmtNum(s.rO_PointTotal ?? 0)}</td>
                        <td>{s.dlcpName ? `${s.dlCode} — ${s.dlcpName}` : (s.dlCode || '—')}</td>
                      </tr>
                    ))}
                    {filteredServices.length === 0 && (
                      <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa phát sinh lượt dịch vụ trong kỳ này.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* TAB 6: ĐẠI LÝ TRUY VẤN */}
          {activeTab === 'dealer' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Danh sách Đại lý được phép truy vấn hội viên</h3>
                  <div className="muted">Nhật ký đại lý 3S đã tra cứu và liên kết phục vụ hội viên</div>
                </div>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th><th>Mã Đại lý</th><th>Tên đại lý</th><th>Ngày truy vấn</th><th>Ghi chú</th><th>Trạng thái</th>
                    </tr>
                  </thead>
                  <tbody>
                    {queryDealers.map((d, i) => (
                      <tr key={(d.dlcpCode || i) + '_' + i}>
                        <td>{i + 1}</td>
                        <td className="mono"><b>{d.dlcpCode}</b></td>
                        <td><b>{d.dlcpName || d.dlcpCode}</b></td>
                        <td className="mono">{fmtDateTime(d.queryDate || d.logLUDTimeUTC)}</td>
                        <td className="muted">{d.remark || '—'}</td>
                        <td><StatusBadge value={d.flagActive} /></td>
                      </tr>
                    ))}
                    {queryDealers.length === 0 && (
                      <tr><td colSpan={6} className="center muted" style={{ padding: 20 }}>Chưa có lịch sử đại lý truy vấn hội viên này.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* TAB 7: VOUCHER */}
          {activeTab === 'voucher' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Quản lý &amp; Giao dịch Voucher hội viên</h3>
                  <div className="muted">Theo dõi ví Voucher đang sở hữu, lịch sử tặng và sử dụng Voucher tại xưởng</div>
                </div>
              </div>
              <div className="filter-bar">
                <div className="f-item"><label>Từ ngày</label><input type="date" value={vcFrom} onChange={e => setVcFrom(e.target.value)} /></div>
                <div className="f-item"><label>Đến ngày</label><input type="date" value={vcTo} onChange={e => setVcTo(e.target.value)} /></div>
                <div className="f-item" style={{ minWidth: 280 }}>
                  <label>Chế độ hiển thị</label>
                  <div className="row" style={{ gap: 12, paddingTop: 6 }}>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0 }}>
                      <input type="radio" name="vc-mode" checked={voucherMode === 'active'} onChange={() => setVoucherMode('active')} /> Voucher hiện có ({vouchers.length})
                    </label>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0 }}>
                      <input type="radio" name="vc-mode" checked={voucherMode === 'gift'} onChange={() => setVoucherMode('gift')} /> Voucher tặng
                    </label>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, margin: 0 }}>
                      <input type="radio" name="vc-mode" checked={voucherMode === 'use'} onChange={() => setVoucherMode('use')} /> Sử dụng voucher
                    </label>
                  </div>
                </div>
              </div>

              {voucherMode === 'active' ? (
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>STT</th><th>Mã Voucher</th><th className="right">Tổng điểm</th>
                        <th className="right">Điểm còn lại</th><th className="right">Giới hạn/lần</th>
                        <th>Lượt còn / Tổng lượt</th><th>Ngày hết hạn</th><th>Trạng thái</th>
                      </tr>
                    </thead>
                    <tbody>
                      {vouchers.map((v, i) => (
                        <tr key={v.voucherNo || i}>
                          <td>{i + 1}</td>
                          <td className="mono"><b>{v.voucherNo}</b></td>
                          <td className="right tnum">{fmtNum(v.pointVCTotal)}</td>
                          <td className="right tnum" style={{ fontWeight: 700, color: 'var(--ok)' }}>{fmtNum(v.pointVCRemain)}</td>
                          <td className="right tnum">{fmtNum(v.pointVCLimit)}</td>
                          <td className="tnum">{v.qtyUseVCRemain} / {v.qtyUseVCLimit}</td>
                          <td className="mono">{fmtDate(v.pointExpireDate)}</td>
                          <td><StatusBadge value={v.flagActive} /></td>
                        </tr>
                      ))}
                      {vouchers.length === 0 && (
                        <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Hội viên chưa có Voucher khả dụng.</td></tr>
                      )}
                    </tbody>
                  </table>
                </div>
              ) : (
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>Số giao dịch</th><th>Loại giao dịch</th><th>Đại lý GD</th><th>Ngày thực hiện</th>
                        <th className="right">Giá trị biến động</th><th>Mã kỳ xét hạng</th><th>Hạng SD</th>
                        <th>Hạng thực</th><th>Người thực hiện</th><th>Mã tham chiếu</th>
                        <th className="right">Còn lại</th><th>Lượt còn</th>
                      </tr>
                    </thead>
                    <tbody>
                      {filteredVoucherTxs.map((t, i) => (
                        <tr key={t.autoId || i}>
                          <td className="mono"><b>{t.refNo}</b></td>
                          <td><StatusBadge value={t.dealPointType} /></td>
                          <td className="mono">{t.dlCode || '—'}</td>
                          <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(t.createDTimeUTC)}</td>
                          <td className="right tnum" style={{ fontWeight: 700 }}>{fmtNum(t.pointChTotal)}</td>
                          <td className="mono">{t.cardNo}</td>
                          <td><RankBadge rank={t.cardTypeUse} /></td>
                          <td><RankBadge rank={t.cardTypeInit} /></td>
                          <td>{t.createBy || '—'}</td>
                          <td className="mono">{t.ic_VoucherNo || t.refCode01 || '—'}</td>
                          <td className="right tnum">{fmtNum(t.pointVCRemain)}</td>
                          <td className="tnum">{t.qtyUseVCRemain ?? '—'}</td>
                        </tr>
                      ))}
                      {filteredVoucherTxs.length === 0 && (
                        <tr><td colSpan={12} className="center muted" style={{ padding: 20 }}>Không có giao dịch Voucher ở chế độ đang chọn.</td></tr>
                      )}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          )}

          {/* TAB 8: CHIẾT KHẤU DỊCH VỤ */}
          {activeTab === 'discount' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Lịch sử Chiết khấu dịch vụ theo Hạng thẻ</h3>
                  <div className="muted">Sổ cái chiết khấu áp dụng trên các hóa đơn sửa chữa RO</div>
                </div>
              </div>
              <div className="filter-bar">
                <div className="f-item"><label>Từ ngày</label><input type="date" value={discFrom} onChange={e => setDiscFrom(e.target.value)} /></div>
                <div className="f-item"><label>Đến ngày</label><input type="date" value={discTo} onChange={e => setDiscTo(e.target.value)} /></div>
                <button type="button" className="btn gray sm" onClick={() => { setDiscFrom(''); setDiscTo('') }}>Đặt lại</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Số giao dịch</th><th>Mã kỳ xét hạng</th><th>Hạng SD</th><th>Hạng thực</th>
                      <th>ĐL đặc cách</th><th>Ngày thực hiện</th><th className="right">% Chiết khấu</th>
                      <th className="right">Tổng tiền CK</th><th>Đại lý giao dịch</th><th className="right">Doanh thu chiết khấu</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredDiscounts.map((d, i) => (
                      <tr key={d.autoId || d.refNo || i}>
                        <td className="mono"><b>{d.refNo}</b></td>
                        <td className="mono">{d.cardNo}</td>
                        <td><RankBadge rank={d.cardTypeUse} /></td>
                        <td><RankBadge rank={d.cardTypeInit} /></td>
                        <td className="mono">{d.dlCodeExceptionally || '—'}</td>
                        <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(d.createDTimeUTC || d.createDate)}</td>
                        <td className="right tnum">{d.policyDiscountRate ?? 0}%</td>
                        <td className="right tnum" style={{ fontWeight: 700, color: 'var(--brand)' }}>{fmtMoney(d.pointChTotal)}</td>
                        <td>{d.dlName ? `${d.dlCode} — ${d.dlName}` : (d.dlCode || '—')}</td>
                        <td className="right tnum">{fmtMoney(d.amountForDC)}</td>
                      </tr>
                    ))}
                    {filteredDiscounts.length === 0 && (
                      <tr><td colSpan={10} className="center muted" style={{ padding: 20 }}>Chưa có giao dịch chiết khấu dịch vụ.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* TAB 9: LỊCH SỬ ĐỔI THÔNG TIN */}
          {activeTab === 'history' && (
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Lịch sử đổi thông tin hội viên</h3>
                  <div className="muted">Nhật ký các phiếu đề nghị thay đổi thông tin hội viên đã được phê duyệt hoàn tất</div>
                </div>
              </div>
              <div className="filter-bar">
                <div className="f-item"><label>Ngày duyệt từ</label><input type="date" value={histFrom} onChange={e => setHistFrom(e.target.value)} /></div>
                <div className="f-item"><label>Đến ngày</label><input type="date" value={histTo} onChange={e => setHistTo(e.target.value)} /></div>
                <button type="button" className="btn gray sm" onClick={() => { setHistFrom(''); setHistTo('') }}>Đặt lại</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Số đề nghị</th><th>Loại đề nghị</th><th>Thông tin sửa</th>
                      <th>Giá trị cũ</th><th>Giá trị mới</th><th>Đại lý đề nghị</th><th>Ngày duyệt</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredHistory.map((h, i) => (
                      <tr key={(h.requestNo || i) + '_' + i}>
                        <td className="mono"><b>{h.requestNo}</b></td>
                        <td><span className="pill">{h.requestType || 'CHANGEINFO'}</span></td>
                        <td><b>{h.columnCode || '—'}</b></td>
                        <td className="muted">{h.columnValueOld || '—'}</td>
                        <td style={{ fontWeight: 700, color: 'var(--brand)' }}>{h.columnValueNew || '—'}</td>
                        <td className="mono">{h.dlCodeRequest || '—'}</td>
                        <td className="mono" style={{ fontSize: 12 }}>{fmtDateTime(h.finishDTimeUTC || h.approveDTimeUTC)}</td>
                      </tr>
                    ))}
                    {filteredHistory.length === 0 && (
                      <tr><td colSpan={7} className="center muted" style={{ padding: 20 }}>Chưa có lịch sử thay đổi thông tin được duyệt.</td></tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Inline Action Modals */}
      {showException && cardDetail && (
        <QuickExceptionModal
          card={cardDetail}
          member={member}
          onClose={() => setShowException(false)}
          onSaved={(newCardNo) => {
            setShowException(false)
            notify(true, `Đã gửi yêu cầu đặc cách thành công (${newCardNo || 'chờ duyệt'})!`)
            loadHeaderAndSummary()
            onChanged?.()
          }}
        />
      )}

      {showEarn && cardDetail && (
        <QuickEarnModal
          card={cardDetail}
          member={member}
          onClose={() => setShowEarn(false)}
          onSaved={(resData) => {
            setShowEarn(false)
            notify(true, `Đã ghi nhận giao dịch điểm (${resData?.crd_CardTransaction?.refNo || 'Thành công'})!`)
            loadHeaderAndSummary()
            loadTabCountsAndAll()
            onChanged?.()
          }}
        />
      )}

      {showRedeemPromo && cardDetail && (
        <QuickRedeemPromoModal
          card={cardDetail}
          member={member}
          eligible={promoEligible}
          onClose={() => setShowRedeemPromo(false)}
          onSaved={() => {
            setShowRedeemPromo(false)
            notify(true, 'Đã ghi nhận sử dụng ưu đãi cho hội viên!')
            loadHeaderAndSummary()
            loadTabCountsAndAll()
            onChanged?.()
          }}
        />
      )}

      {showBuyUsed && (
        <BuyUsedCarModal
          member={member}
          onClose={() => setShowBuyUsed(false)}
          onSaved={(newMember, approved) => {
            setShowBuyUsed(false)
            notify(true, `Đã ${approved ? 'Lưu và Duyệt' : 'Lưu'} hồ sơ mua xe đã qua sử dụng (${newMember?.memberNo || ''})!`)
            loadHeaderAndSummary()
            onChanged?.()
          }}
        />
      )}
    </div>
  )
}

function QuickExceptionModal({ card, member, onClose, onSaved }) {
  const [targetRank, setTargetRank] = useState('P')
  const [dlMain, setDlMain] = useState(member.dlCodeRegis || 'DL001')
  const [dealers, setDealers] = useState([member.dlCodeRegis || 'DL001'])
  const [remark, setRemark] = useState('Đề xuất đặc cách hội viên VIP')
  const [showPick, setShowPick] = useState(false)
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.crdCardRequestException({
        CardNo: card.cardNo,
        CardTypeUse: targetRank,
        DLCodeExceptionally: dlMain,
        DealerUseExceptions: dealers,
        Remark: remark
      })
      onSaved(r.newCardNo || r.data?.crd_Card?.cardNo || '')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Yêu cầu Đặc cách hội viên — ${member.memberNo}`}
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="qd-exc-form" className="btn" disabled={saving}>{saving ? 'Đang gửi...' : 'Gửi YC đặc cách'}</button>
        </>
      }
    >
      <form id="qd-exc-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div>
            <label>Hạng đặc cách đề xuất *</label>
            <select value={targetRank} onChange={e => setTargetRank(e.target.value)}>
              <option value="S">S — Bạc</option>
              <option value="G">G — Vàng</option>
              <option value="P">P — Bạch kim</option>
            </select>
          </div>
          <PickerField label="Đại lý yêu cầu" type="dealer" value={dlMain} onChange={setDlMain} />
        </div>
        <div style={{ marginBottom: 12 }}>
          <div className="row" style={{ marginBottom: 6 }}>
            <label style={{ margin: 0 }}>Đại lý áp dụng đặc cách ({dealers.length}) *</label>
            <button type="button" className="btn ghost xs" onClick={() => setShowPick(true)}>+ Chọn đại lý</button>
          </div>
          <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>
            {dealers.map(d => (
              <span key={d} className="pill">
                {d} <button type="button" style={{ border: 'none', background: 'none', cursor: 'pointer', fontWeight: 700 }} onClick={() => setDealers(p => p.filter(x => x !== d))}>×</button>
              </span>
            ))}
          </div>
        </div>
        <div><label>Lý do đặc cách</label><input value={remark} onChange={e => setRemark(e.target.value)} /></div>
      </form>
      {showPick && (
        <PopupPickerModal
          type="dealer"
          multi
          onClose={() => setShowPick(false)}
          onSelect={(arr) => {
            const codes = arr.map(r => getPropCI(r, 'dlcpCode')).filter(Boolean)
            setDealers(prev => Array.from(new Set([...prev, ...codes])))
          }}
        />
      )}
    </Modal>
  )
}

function QuickEarnModal({ card, member, onClose, onSaved }) {
  const [dealType, setDealType] = useState('POINTINCREASE')
  const [amount, setAmount] = useState(1500000)
  const [points, setPoints] = useState(0)
  const [dlCode, setDlCode] = useState(member.dlCodeRegis || 'DL001')
  const [remark, setRemark] = useState('Tích điểm nhanh từ hồ sơ hội viên')
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.crdTxCreate({
        CardNo: card.cardNo,
        DealPointType: dealType,
        AmountChTotal: Number(amount) || 0,
        PointRef: Number(points) || 0,
        DLCode: dlCode,
        Remark: remark
      })
      onSaved(r.data)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Tích điểm nhanh — ${member.memberNo} (${card.cardNo})`}
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="qd-earn-form" id="btn-confirm-quick-earn" className="btn" disabled={saving}>
            {saving ? 'Đang ghi nhận...' : 'Xác nhận giao dịch'}
          </button>
        </>
      }
    >
      <form id="qd-earn-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div>
            <label>Loại giao dịch *</label>
            <select value={dealType} onChange={e => setDealType(e.target.value)}>
              <option value="POINTINCREASE">Tích điểm dịch vụ</option>
              <option value="POINTUSE">Tiêu điểm thanh toán</option>
              <option value="SALES">Tích điểm mua xe</option>
            </select>
          </div>
          <div>
            <label>Giá trị hóa đơn (VNĐ)</label>
            <input type="number" id="qd-earn-amount" value={amount} onChange={e => setAmount(e.target.value)} />
          </div>
          <div>
            <label>Số điểm (0 = tự quy đổi 1.000đ = 1 điểm)</label>
            <input type="number" value={points} onChange={e => setPoints(e.target.value)} />
          </div>
          <PickerField label="Đại lý thực hiện" type="dealer" value={dlCode} onChange={setDlCode} />
        </div>
        <div><label>Diễn giải</label><input value={remark} onChange={e => setRemark(e.target.value)} /></div>
      </form>
    </Modal>
  )
}

function QuickRedeemPromoModal({ card, member, eligible, onClose, onSaved }) {
  const [dlCode, setDlCode] = useState(member.dlCodeRegis || 'DL001')
  const [items, setItems] = useState(() => (eligible || []).map(x => ({ ...x, qtyUse: 0 })))
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr('')
    const picked = items.filter(x => Number(x.qtyUse) > 0).map(x => ({
      PrProgramCode: x.prProgramCode,
      QtyPrChTotal: Number(x.qtyUse),
      Remark: 'Ghi nhận sử dụng ưu đãi'
    }))
    if (picked.length === 0) return setErr('Vui lòng nhập SL nhận lần này > 0 cho ít nhất 1 chương trình.')
    setSaving(true)
    try {
      await api.dealUsePromoSave({ CardNo: card.cardNo, DLCPCode: dlCode, Lst_Crd_DealUsePromotionDtl: picked })
      onSaved()
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Ghi nhận sử dụng ưu đãi — ${member.memberName}`}
      size="wide"
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="qd-promo-form" className="btn" disabled={saving || items.length === 0}>
            {saving ? 'Đang lưu...' : 'Lưu ghi nhận ưu đãi'}
          </button>
        </>
      }
    >
      <form id="qd-promo-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <PickerField label="Đại lý ghi nhận" type="dealer" value={dlCode} onChange={setDlCode} />
          <div><label>Mã kỳ thẻ</label><input value={card.cardNo} readOnly /></div>
        </div>
        {items.length === 0 ? (
          <div className="muted center" style={{ padding: 18 }}>Hội viên hiện không còn ưu đãi khả dụng trong kỳ thẻ này.</div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Mã CT</th><th>Tên chương trình</th><th className="right">SL còn lại</th><th style={{ width: 140 }}>SL nhận lần này</th></tr></thead>
              <tbody>
                {items.map((x, i) => (
                  <tr key={x.prProgramCode}>
                    <td className="mono"><b>{x.prProgramCode}</b></td>
                    <td>{x.prProgramName}</td>
                    <td className="right tnum">{x.qtyRemain} {x.unit}</td>
                    <td>
                      <input
                        type="number"
                        min="0"
                        max={x.qtyRemain}
                        value={x.qtyUse}
                        onChange={e => setItems(p => p.map((r, idx) => idx === i ? { ...r, qtyUse: e.target.value } : r))}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </form>
    </Modal>
  )
}

function BuyUsedCarModal({ member, onClose, onSaved }) {
  const [f, setF] = useState({
    MemberName: '',
    PhoneNo: '',
    IDCardNo: '',
    MemberGender: 'M',
    DateOfBirth: '1990-01-01',
    MemAddress: member.memAddress || 'Hà Nội',
    ProvinceCode: member.provinceCode || '01',
    DistrictCode: member.districtCode || '001',
    CarNo: member.carNo || '',
    VIN: member.vin || '',
    ModelCode: member.modelCode || 'SU2ID-CKD',
    ModelName: member.modelName || 'VinaCore CUV',
    TradeMarkCode: member.tradeMarkCode || 'VINACORE',
    DLCodeRegis: member.dlCodeRegis || 'DL001',
    OrgID: member.orgID || '3253935001',
    CardTypeUse: 'I',
    CardTypeInit: 'I',
    PurchaseType: 'BUYUSED',
    SourceRegisType: 'OFF',
    OldMemberNo: member.memberNo,
    Remark: `Mua lại xe đã qua sử dụng từ hội viên ${member.memberNo}`
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const up = (k, v) => setF(p => ({ ...p, [k]: v }))

  const submit = async (approve) => {
    setErr('')
    if (!f.MemberName.trim() || !f.PhoneNo.trim() || !f.CarNo.trim() || f.VIN.trim().length !== 17) {
      return setErr('Vui lòng nhập đủ Họ tên chủ mới, SĐT, Biển số xe và Số khung VIN (17 ký tự).')
    }
    setSaving(true)
    try {
      const res = approve ? await api.crdMemberSaveAndApprove(f) : await api.crdMemberSave(f)
      onSaved(res.data?.crd_Member, approve)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Đăng ký Mua xe đã qua sử dụng — VIN ${member.vin || member.carNo}`}
      size="wide"
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" className="btn ghost" disabled={saving} onClick={() => submit(false)}>Lưu nháp</button>
          <button type="button" className="btn" disabled={saving} onClick={() => submit(true)}>
            {saving ? 'Đang xử lý...' : 'Lưu và Duyệt chuyển chủ'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="flash ok" style={{ marginBottom: 12 }}>
        <span>Khi duyệt chuyển chủ xe đã qua sử dụng, hệ thống sẽ tự động ngưng hiệu lực kỳ thẻ cũ của hội viên <b>{member.memberNo}</b> và cấp thẻ mới cho chủ sở hữu mới.</span>
      </div>
      <div className="form-grid">
        <div><label>Họ và tên chủ xe mới *</label><input value={f.MemberName} onChange={e => up('MemberName', e.target.value)} placeholder="Trần Văn B" /></div>
        <div><label>Số điện thoại *</label><input value={f.PhoneNo} onChange={e => up('PhoneNo', e.target.value)} placeholder="0912345678" /></div>
        <div><label>CMT / CCCD</label><input value={f.IDCardNo} onChange={e => up('IDCardNo', e.target.value)} /></div>
        <div><label>Biển số xe *</label><input value={f.CarNo} onChange={e => up('CarNo', e.target.value)} /></div>
        <div><label>Số khung (VIN) *</label><input value={f.VIN} onChange={e => up('VIN', e.target.value)} readOnly={Boolean(member.vin)} maxLength={17} /></div>
        <div><label>Dòng xe</label><input value={f.ModelName} onChange={e => up('ModelName', e.target.value)} /></div>
        <PickerField label="Đại lý tiếp nhận" type="dealer" value={f.DLCodeRegis} onChange={v => up('DLCodeRegis', v)} />
        <div><label>Địa chỉ</label><input value={f.MemAddress} onChange={e => up('MemAddress', e.target.value)} /></div>
      </div>
      <div><label>Ghi chú</label><input value={f.Remark} onChange={e => up('Remark', e.target.value)} /></div>
    </Modal>
  )
}
