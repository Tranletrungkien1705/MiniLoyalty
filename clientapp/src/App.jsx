/**
 * App.jsx — Khung ứng dụng VinaCore UI/UX Pro Max (1-Sidebar + Topbar Hub) cho Hyundai Membership Loyalty.
 * - White Sticky Topbar (56px): Hamburger mobile + Thu gọn Sidebar + VinaAppSwitcherButton + Brand + Ngữ cảnh trang + VinaNotifBell + VinaLanguageSwitcher + Ctrl+K + Cổng KH + Tài khoản MiniSSO [tenant].
 * - Single Left Sidebar (#ffffff, 248px, nhóm menu mặc định đóng, thu gọn được + Mobile Slide-Over Drawer).
 * - Global VinaRowDetailHost cho double-click xem chi tiết dòng bảng.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import DashboardPage from './pages/DashboardPage'
import CrdMembersPage from './pages/CrdMembersPage'
import CrdCardsPage from './pages/CrdCardsPage'
import PointTransactionsPage from './pages/PointTransactionsPage'
import PromotionsVouchersPage from './pages/PromotionsVouchersPage'
import ReportsHubPage from './pages/ReportsHubPage'
import QuickLoyaltyPage from './pages/QuickLoyaltyPage'
import GenericModulePage from './pages/GenericModulePage'
import SystemPortalPage from './pages/SystemPortalPage'
import MemberChangeInfoPage from './pages/MemberChangeInfoPage'
import { RoSettlementCreatePage, RoSettlementDetailPage, Member360Page, PromotionDetailPage } from './pages/LoyaltyDetailPages'
import './vinacore-ui/styles/vinacore-responsive.css'
import { VinaCopilotDrawer, VinaLanguageSwitcher, VinaAppSwitcherButton, VinaNotifBell, VinaRowDetailHost } from './vinacore-ui'
import { VinaPageExportProvider, useVinaPageExportContext } from './vinacore-ui/components/VinaPageExportContext'

function groupIcon(groupTitle = '') {
  if (groupTitle.includes('Hội viên')) return 'users'
  if (groupTitle.includes('Giao dịch')) return 'finance'
  if (groupTitle.includes('Khuyến mãi')) return 'gift'
  if (groupTitle.includes('Báo cáo')) return 'chart'
  if (groupTitle.includes('Xe') || groupTitle.includes('Đại lý')) return 'car'
  if (groupTitle.includes('Hệ thống') || groupTitle.includes('Phân quyền')) return 'shield'
  return 'layers'
}

function HamburgerIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <line x1="3" y1="6" x2="21" y2="6" />
      <line x1="3" y1="12" x2="21" y2="12" />
      <line x1="3" y1="18" x2="21" y2="18" />
    </svg>
  )
}

function SidebarToggleIcon({ collapsed }) {
  return collapsed ? (
    <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect width="18" height="18" x="3" y="3" rx="2" />
      <path d="M9 3v18" />
      <path d="m14 9 3 3-3 3" />
    </svg>
  ) : (
    <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect width="18" height="18" x="3" y="3" rx="2" />
      <path d="M9 3v18" />
      <path d="m16 15-3-3 3-3" />
    </svg>
  )
}

function ChevronIcon({ expanded }) {
  return expanded ? (
    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="m6 9 6 6 6-6" />
    </svg>
  ) : (
    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="m9 18 6-6-6-6" />
    </svg>
  )
}

function isLinkMatched(to, loc) {
  const [p, qs] = to.split('?')
  if (qs) {
    if (loc.pathname !== p) return false
    const targetSp = new URLSearchParams(qs)
    const curSp = new URLSearchParams(loc.search)
    for (const [k, v] of targetSp.entries()) {
      if (curSp.get(k) !== v) return false
    }
    return true
  }
  if (loc.pathname !== p) return false
  if ((p === '/transactions' || p === '/promotions') && loc.search.includes('tab=')) return false
  if (p === '/reports' && loc.search.includes('id=')) return false
  return true
}

const MASTER_GROUP_ORDER = [
  '2. Hội viên & Thẻ (Crd/Req)',
  '3. Giao dịch & Tích điểm',
  '4. Khuyến mãi & Voucher',
  '5. Chính sách & Tham số',
  '6. Đại lý, KH & Ánh xạ',
  '7. Báo cáo & Đối soát (Rpt*)',
  '8. Hệ thống, Phân quyền & Inos',
  '9. Danh mục Xe & Địa bàn',
]

function buildProcessTiers() {
  const byGroup = new Map()
  for (const m of CATALOG_REGISTRY) {
    if (!byGroup.has(m.group)) byGroup.set(m.group, [])
    byGroup.get(m.group).push(m)
  }

  const masterGroups = MASTER_GROUP_ORDER
    .map(gTitle => ({
      title: gTitle,
      items: (byGroup.get(gTitle) || []).map(m => ({
        to: `/catalog/${m.id}`,
        label: m.title,
        sub: m.code,
        icon: groupIcon(m.group),
      })),
    }))
    .filter(g => g.items.length > 0)

  return {
    tiers: [
      {
        key: 'tier1',
        tierNo: 1,
        phase: 'input',
        title: 'Hội viên & Chính sách Thẻ',
        items: [
          { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
          { to: '/crd-members', label: 'Hội viên Loyalty', icon: 'users' },
          { to: '/crd-cards', label: 'Thẻ & Xét hạng (I/N/S/G/P)', icon: 'card' },
          { to: '/promotions?tab=promo', label: 'Chính sách CT Ưu đãi', icon: 'gift' },
          { to: '/promotions?tab=voucherNew', label: 'Tặng Voucher & Điểm Xe mới', icon: 'gift' },
        ],
      },
      {
        key: 'tier2',
        tierNo: 2,
        phase: 'process',
        title: 'Tích điểm Sửa chữa & Voucher',
        items: [
          { to: '/transactions?tab=ro', label: 'Tích điểm Lệnh sửa chữa', icon: 'wrench' },
          { to: '/promotions?tab=usePromo', label: 'Đổi điểm & Áp E-Voucher', icon: 'gift' },
          { to: '/promotions?tab=memberVc', label: 'Voucher Hội viên', icon: 'award' },
          { to: '/quick-loyalty', label: 'Tích điểm nhanh & Đổi quà', icon: 'award' },
          { to: '/transactions?tab=batch', label: 'Tích điểm Mua xe & Sinh nhật', icon: 'car' },
        ],
      },
      {
        key: 'tier3',
        tierNo: 3,
        phase: 'approve',
        title: 'Duyệt hai bước & Bù trừ',
        items: [
          { to: '/transactions?tab=tx', label: 'Sổ cái & Hoàn tác giao dịch', icon: 'shield' },
          { to: '/catalog/crd-member-change-info', label: 'Duyệt Đổi thông tin Hội viên', icon: 'users' },
          { to: '/reports?id=biLiability', label: 'Bù trừ & Công nợ Đại lý', icon: 'finance' },
          { to: '/reports?id=summary', label: 'Tổng hợp Đối soát Kỳ', icon: 'chart' },
        ],
      },
      {
        key: 'tier4',
        tierNo: 4,
        phase: 'done',
        title: 'Điểm hết hạn, Báo cáo & Danh mục',
        items: [
          { to: '/transactions?tab=fifo', label: 'Điểm sắp hết hạn', icon: 'layers' },
          { to: '/reports', label: 'Trung tâm 13 Báo cáo', icon: 'chart', count: 13 },
          { to: '/system/api-portal', label: 'Cổng WebAPI Tích hợp', icon: 'globe' },
          { to: '/system/about', label: 'Giới thiệu & Tổng đài 3S', icon: 'info' },
        ],
      },
    ],
    masterGroups,
  }
}

function Shell({ user, ssoInfo, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [openGroups, setOpenGroups] = useState({})
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [sessionModalOpen, setSessionModalOpen] = useState(false)
  const [exportErr, setExportErr] = useState('')
  const [exportBusy, setExportBusy] = useState('')
  const downOnSessionBackdrop = useRef(false)
  const loc = useLocation()
  const nav = useNavigate()
  const { exportConfig } = useVinaPageExportContext()
  const [masterOpen, setMasterOpen] = useState(false)

  const ssoAuthority = (ssoInfo?.ssoAuthority || 'https://minisso-pw2f.onrender.com').replace(/\/$/, '')

  useEffect(() => {
    setMobileNavOpen(false)
    setExportErr('')
  }, [loc.pathname, loc.search])

  const { tiers, masterGroups } = useMemo(() => buildProcessTiers(), [])

  const findTierForPath = (pathname, search = '') => {
    if (pathname === '/') return 'tier1'
    for (const tier of tiers) {
      if (tier.items.some(it => it.to !== '/' && isLinkMatched(it.to, { pathname, search }))) {
        return tier.key
      }
    }
    if (pathname.startsWith('/catalog/')) return 'tier4'
    if (pathname.startsWith('/reports')) return search.includes('id=biLiability') || search.includes('id=summary') ? 'tier3' : 'tier4'
    if (pathname.startsWith('/ro-settlements')) return 'tier2'
    if (pathname.startsWith('/members/')) return 'tier1'
    if (pathname.startsWith('/promotions/')) return 'tier1'
    if (pathname.startsWith('/transactions')) return search.includes('tab=fifo') ? 'tier4' : search.includes('tab=tx') ? 'tier3' : 'tier2'
    if (pathname.startsWith('/promotions') || pathname.startsWith('/quick-loyalty')) return search.includes('tab=promo') || search.includes('tab=voucherNew') ? 'tier1' : 'tier2'
    if (pathname.startsWith('/crd-')) return 'tier1'
    return 'tier1'
  }

  const [activeTier, setActiveTier] = useState(() => findTierForPath(loc.pathname, loc.search))

  useEffect(() => {
    setActiveTier(findTierForPath(loc.pathname, loc.search))
  }, [loc.pathname, loc.search, tiers])

  const toggleGroup = (key) => setOpenGroups(o => ({ ...o, [key]: !o[key] }))

  const EXPORT_ROUTES = ['/', '/crd-members', '/crd-cards', '/transactions', '/promotions', '/promotions/', '/ro-settlements/', '/members/', '/reports', '/quick-loyalty', '/catalog/']
  const exportAllowed = EXPORT_ROUTES.some(p => loc.pathname === p || (p.endsWith('/') && p.length > 1 && loc.pathname.startsWith(p)))
  const exportExcelFn = exportAllowed ? (exportConfig?.onExportExcel || exportConfig?.onExcel) : null
  const exportPdfFn = exportAllowed ? (exportConfig?.onExportPdf || exportConfig?.onPdf) : null
  const showOfficialPointDistBtn = loc.pathname === '/' || loc.pathname === '/reports'

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(o => !o)
      } else if (e.key === 'Escape' && sessionModalOpen) {
        setSessionModalOpen(false)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [sessionModalOpen])

  const paletteItems = useMemo(() => {
    const list = []
    for (const tier of tiers) {
      for (const it of tier.items) {
        list.push({ label: it.label, group: tier.title, path: it.to })
      }
    }
    for (const g of masterGroups) {
      for (const it of g.items) {
        list.push({ label: it.label, group: g.title, path: it.to })
      }
    }
    return list
  }, [tiers, masterGroups])

  const activeCrumb = useMemo(() => {
    for (const tier of tiers) {
      const hit = tier.items.find(it => isLinkMatched(it.to, loc))
      if (hit) return { tab: tier.title, section: tier.title, label: hit.label }
    }
    for (const g of masterGroups) {
      const hit = g.items.find(it => loc.pathname === it.to)
      if (hit) return { tab: 'Danh mục dùng chung', section: g.title, label: hit.label }
    }
    if (loc.pathname.startsWith('/members/')) return { tab: 'Hội viên & Chính sách Thẻ', section: 'Hội viên', label: 'Hồ sơ Hội viên 360' }
    if (loc.pathname === '/ro-settlements/new') return { tab: 'Tích điểm Sửa chữa & Voucher', section: 'Quyết toán RO', label: 'Tạo Quyết toán RO' }
    if (loc.pathname.startsWith('/ro-settlements/')) return { tab: 'Tích điểm Sửa chữa & Voucher', section: 'Quyết toán RO', label: 'Chi tiết Quyết toán RO' }
    if (loc.pathname.startsWith('/promotions/')) return { tab: 'Hội viên & Chính sách Thẻ', section: 'Ưu đãi', label: 'Chi tiết CT Ưu đãi' }
    return { tab: 'Hyundai Membership', section: 'Điều hành', label: 'Bảng điều hành' }
  }, [tiers, masterGroups, loc])

  const totalTabItems = useMemo(
    () => tiers.reduce((acc, t) => acc + t.items.length, 0) + CATALOG_REGISTRY.length,
    [tiers]
  )

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }

  const runPageExport = async (kind) => {
    const fn = kind === 'excel'
      ? exportExcelFn
      : kind === 'point-dist'
        ? () => api.exportOfficialBaoCaoPhanBoDiemXlsx()
        : exportPdfFn
    if (!fn) return
    setExportErr('')
    setExportBusy(kind)
    try {
      await fn()
    } catch (e) {
      setExportErr(e?.message || 'Không thể xuất tệp ở màn hình này.')
    } finally {
      setExportBusy('')
    }
  }

  const tenantLabel = user?.tenant || user?.orgID || 'VinaCore'
  const displayName = user?.userName || user?.name || user?.userCode || 'Quản trị viên'

  return (
    <div className="ml-shell">
      <VinaRowDetailHost />
      <header className="ml-topbar">
        <div className="ml-top-left">
          <button type="button" className="ml-mobile-toggle" onClick={() => setMobileNavOpen(o => !o)} aria-label="Mở menu">
            <HamburgerIcon />
          </button>
          <button
            type="button"
            className="vc-tb-btn vc-tb-icon ml-desktop-toggle"
            onClick={() => setSidebarCollapsed(c => !c)}
            aria-label={sidebarCollapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
            title={sidebarCollapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
          >
            <SidebarToggleIcon collapsed={sidebarCollapsed} />
          </button>
          <VinaAppSwitcherButton />
          <NavLink to="/" className="ml-brand">
            <div className="ml-brand-mark">HM</div>
            <div style={{ minWidth: 0 }}>
              <div className="ml-brand-name">Hyundai Membership</div>
              <div className="ml-brand-sub">Giải pháp khách hàng thân thiết doanh nghiệp</div>
            </div>
          </NavLink>
        </div>

        <div className="vc-top-context" title={`${activeCrumb.tab} · ${exportConfig?.label || activeCrumb.label}`}>
          <span>{activeCrumb.tab}</span>
          <span>/</span>
          <b>{exportConfig?.label || activeCrumb.label}</b>
        </div>

        <div className="ml-top-right">
          <VinaNotifBell />
          <VinaLanguageSwitcher />
          <button
            type="button"
            id="btn-cmd-palette"
            className="ml-top-btn"
            onClick={() => setCmdOpen(true)}
            title="Tìm nhanh phân hệ (Ctrl+K)"
          >
            <Icon name="search" size={14} />
            <span className="ml-top-label">Tìm</span>
            <span className="ml-kbd">Ctrl+K</span>
          </button>

          <a
            href={`${ssoAuthority}/customer`}
            target="_blank"
            rel="noreferrer"
            className="ml-top-btn ml-top-portal"
            title="Mở Cổng Khách hàng Hyundai Membership"
          >
            <Icon name="globe" size={14} />
            <span className="ml-top-label">Cổng KH</span>
          </a>

          <button
            type="button"
            className="ml-user-badge"
            style={{ cursor: 'pointer' }}
            onClick={() => setSessionModalOpen(true)}
            title={`Phiên làm việc: [${tenantLabel}] ${displayName}`}
          >
            [{tenantLabel}] {displayName}
          </button>

          <button type="button" id="btn-logout" className="ml-top-btn" onClick={onLogout}>
            Đăng xuất
          </button>
        </div>
      </header>

      <div className="ml-body">
        {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
        <aside className={`ml-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Menu phân hệ con">
          <div className="ml-sidebar-head">
            <span className="ml-sidebar-title">Menu chức năng</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                id="btn-sidebar-toggle"
                className="ml-collapse-btn"
                onClick={() => setSidebarCollapsed(c => !c)}
                aria-label={sidebarCollapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
                title={sidebarCollapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
              >
                <SidebarToggleIcon collapsed={sidebarCollapsed} />
              </button>
              {mobileNavOpen && (
                <button
                  type="button"
                  className="ml-collapse-btn"
                  onClick={() => setMobileNavOpen(false)}
                  aria-label="Đóng menu"
                >
                  ✕
                </button>
              )}
            </div>
          </div>

          <div className="ml-sidebar-search">
            <input
              id="sidebar-filter-input"
              placeholder={`Lọc nhanh (${totalTabItems} mục)...`}
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="ml-subnav">
            {tiers.map(tier => {
              const visible = filterItems(tier.items)
              const showMaster = tier.key === 'tier4' && (masterOpen || Boolean(q))
              const masterMatchCount = masterGroups.reduce((acc, g) => acc + filterItems(g.items).length, 0)
              if (visible.length === 0 && !(tier.key === 'tier4' && masterMatchCount > 0)) return null
              const isTierActive = activeTier === tier.key
              const tierOpen = Boolean(q) || Boolean(openGroups[tier.key])
              return (
                <div key={tier.key} className={`ml-tier-block ${isTierActive ? 'tier-active' : ''}`}>
                  <button
                    type="button"
                    className={`ml-tier-head ml-group-btn tier-phase-${tier.phase}`}
                    title={tier.title}
                    aria-expanded={tierOpen}
                    onClick={() => toggleGroup(tier.key)}
                  >
                    <span className="ml-group-main">
                      <span className="ml-tier-name">{tier.title}</span>
                    </span>
                    <span className="ml-group-chev" aria-hidden="true"><ChevronIcon expanded={tierOpen} /></span>
                  </button>
                  {tierOpen && visible.map(it => {
                    const active = isLinkMatched(it.to, loc)
                    return (
                      <NavLink
                        key={it.to}
                        to={it.to}
                        end={it.end}
                        title={it.label}
                        onClick={() => setMobileNavOpen(false)}
                        className={() => `ml-sublink ${active ? 'active' : ''}`}
                      >
                        <Icon name={it.icon || 'layers'} size={15} />
                        <span className="ml-sublink-label">{it.label}</span>
                        {it.count !== undefined && <span className="ml-sublink-badge">{it.count}</span>}
                      </NavLink>
                    )
                  })}
                  {tierOpen && tier.key === 'tier4' && (
                    <>
                      <button
                        type="button"
                        className="ml-master-toggle"
                        onClick={() => setMasterOpen(o => !o)}
                        aria-expanded={showMaster}
                      >
                        <span>Danh mục dùng chung ({CATALOG_REGISTRY.length})</span>
                        <span className="ml-group-chev" aria-hidden="true"><ChevronIcon expanded={showMaster} /></span>
                      </button>
                      {showMaster && masterGroups.map(sec => {
                        const mVis = filterItems(sec.items)
                        if (mVis.length === 0) return null
                        const secKey = 'm:' + sec.title
                        const secOpen = Boolean(q) || Boolean(openGroups[secKey])
                        return (
                          <div key={sec.title}>
                            <button
                              type="button"
                              className="ml-subsec-title ml-group-btn"
                              aria-expanded={secOpen}
                              onClick={() => toggleGroup(secKey)}
                            >
                              <span>{sec.title}</span>
                              <span className="ml-group-chev" aria-hidden="true"><ChevronIcon expanded={secOpen} /></span>
                            </button>
                            {secOpen && mVis.map(it => (
                              <NavLink
                                key={it.to}
                                to={it.to}
                                title={it.label}
                                onClick={() => setMobileNavOpen(false)}
                                className={({ isActive }) => `ml-sublink ${isActive ? 'active' : ''}`}
                              >
                                <Icon name={it.icon || 'layers'} size={14} />
                                <span className="ml-sublink-label">{it.label}</span>
                              </NavLink>
                            ))}
                          </div>
                        )
                      })}
                    </>
                  )}
                </div>
              )
            })}
          </nav>

          <div className="ml-sidebar-foot">
            <button type="button" onClick={() => { setSessionModalOpen(true); setMobileNavOpen(false) }} style={{ border: 'none', background: 'transparent', cursor: 'pointer', font: 'inherit', color: 'inherit', padding: 0 }}>
              Tài khoản SSO
            </button>
            <NavLink to="/system/about">Thông tin nền tảng</NavLink>
          </div>
        </aside>

        <div className="ml-main">
          <div className="ml-subbar">
            <div className="breadcrumb">
              <span>Hyundai Membership</span>
              <span>/</span>
              <span>{activeCrumb.tab}</span>
              <span>/</span>
              <strong>{exportConfig?.label || activeCrumb.label}</strong>
            </div>
            <div className="row">
              {showOfficialPointDistBtn && (
                <button
                  type="button"
                  id="btn-subbar-phan-bo-diem-xlsx"
                  className="btn ghost sm"
                  disabled={exportBusy === 'point-dist'}
                  onClick={() => runPageExport('point-dist')}
                  title="Tải Báo cáo Phân bổ điểm chính thức 3 sheet (.xlsx)"
                >
                  {exportBusy === 'point-dist' ? 'Đang xuất...' : 'Báo cáo Phân bổ điểm (.xlsx)'}
                </button>
              )}
              {exportExcelFn && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={exportBusy === 'excel'}
                  onClick={() => runPageExport('excel')}
                  title={exportConfig?.label ? `Xuất Excel (.xlsx) — ${exportConfig.label}` : 'Xuất Excel (.xlsx)'}
                >
                  {exportBusy === 'excel' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}
                </button>
              )}
              {exportPdfFn && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={exportBusy === 'pdf'}
                  onClick={() => runPageExport('pdf')}
                  title={exportConfig?.label ? `In / Tải PDF — ${exportConfig.label}` : 'In / Tải PDF'}
                >
                  {exportBusy === 'pdf' ? 'Đang in...' : 'In / Tải PDF'}
                </button>
              )}
            </div>
          </div>

          {exportErr && (
            <div style={{ padding: '8px 20px 0' }}>
              <div className="flash err" role="alert">
                <span>{exportErr}</span>
                <button type="button" className="btn xs gray" onClick={() => setExportErr('')}>×</button>
              </div>
            </div>
          )}

          <main className="content-body">
            <Outlet />
          </main>
        </div>
      </div>

      {sessionModalOpen && (
        <div
          className="modal-bg top"
          onMouseDown={e => { downOnSessionBackdrop.current = e.target === e.currentTarget }}
          onClick={e => {
            if (downOnSessionBackdrop.current && e.target === e.currentTarget) setSessionModalOpen(false)
            downOnSessionBackdrop.current = false
          }}
        >
          <div className="modal" role="dialog" aria-modal="true" aria-label="Thông tin Phiên đăng nhập MiniSSO" onClick={e => e.stopPropagation()}>
            <div className="modal-head">
              <h2>Phiên làm việc &amp; Tài khoản MiniSSO</h2>
              <button type="button" className="btn gray sm" onClick={() => setSessionModalOpen(false)}>Đóng</button>
            </div>
            <div className="modal-body" style={{ display: 'grid', gap: 10 }}>
              <div className="dl">
                <div className="dl-item"><span className="k">Người dùng</span><span className="v">{displayName}</span></div>
                <div className="dl-item"><span className="k">Email / Tài khoản</span><span className="v mono">{user?.email || user?.userCode || '—'}</span></div>
                <div className="dl-item"><span className="k">Tổ chức / Tenant</span><span className="v"><b>{tenantLabel}</b></span></div>
                <div className="dl-item"><span className="k">Vai trò</span><span className="v">{user?.position || (user?.roles || []).join(', ') || 'Thành viên'}</span></div>
              </div>
            </div>
            <div className="modal-foot" style={{ justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
              <div className="row" style={{ gap: 6, flexWrap: 'wrap' }}>
                <a className="btn ghost sm" href={`${ssoAuthority}/privacy-consent`} target="_blank" rel="noreferrer">
                  Đồng thuận NĐ 13 ↗
                </a>
                <a className="btn ghost sm" href={`${ssoAuthority}/portal`} target="_blank" rel="noreferrer">
                  Cổng VinaCore ↗
                </a>
              </div>
              <div className="row" style={{ gap: 6 }}>
                <button type="button" className="btn gray sm" onClick={() => setSessionModalOpen(false)}>Đóng</button>
                <button type="button" className="btn danger sm" onClick={() => { setSessionModalOpen(false); onLogout() }}>
                  Đăng xuất
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      <VinaCopilotDrawer
        key={user?.userCode || user?.email || 'loyalty'}
        botName="LoyaltyCopilot"
        roleLabel={user?.position || user?.userCode || 'CRM · Hội viên'}
        providerLabel="Gemini 3.5 Flash"
        onActionConfirmed={() => window.dispatchEvent(new CustomEvent('vinacore:refresh'))}
      />

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={paletteItems}
        onNavigate={(path) => nav(path)}
      />
    </div>
  )
}

export default function App() {
  const [checked, setChecked] = useState(false)
  const [user, setUser] = useState(null)
  const [ssoInfo, setSsoInfo] = useState(null)
  const [ssoError, setSsoError] = useState(() => {
    try { return new URLSearchParams(window.location.search).get('sso_error') || '' } catch { return '' }
  })

  const startSsoLogin = () => {
    const base = ssoInfo?.ssoLoginUrl || '/api/auth/sso/login'
    const ret = window.location.pathname + window.location.search + window.location.hash
    window.location.assign(base + (base.includes('?') ? '&' : '?') + 'returnTo=' + encodeURIComponent(ret))
  }

  useEffect(() => {
    const sp = new URLSearchParams(window.location.search)
    if (sp.has('sso_error')) {
      sp.delete('sso_error')
      const qs = sp.toString()
      window.history.replaceState(null, '', window.location.pathname + (qs ? '?' + qs : '') + window.location.hash)
    }
  }, [])

  const loadSession = async () => {
    try {
      const [ssoRes, meRes] = await Promise.allSettled([api.ssoSession(), api.me()])
      const sso = ssoRes.status === 'fulfilled' ? ssoRes.value : null
      const me = meRes.status === 'fulfilled' ? meRes.value : null
      if (sso) setSsoInfo(sso)

      if (sso?.authenticated && me?.user) {
        setUser({ ...me.user, tenant: sso.tenant || me.user.orgID || 'VinaCore', roles: sso.roles, isSso: true })
      } else if (sso?.authenticated) {
        setUser({
          userCode: sso.email || sso.name || 'sso-user',
          userName: sso.name || sso.email || 'Quản trị viên',
          email: sso.email || '',
          tenant: sso.tenant || 'VinaCore',
          roles: sso.roles || ['CRM'],
          position: (sso.roles || []).join(', ') || 'Thành viên',
          isSso: true,
        })
      } else if (me?.user) {
        setUser({ ...me.user, tenant: me.user.orgID || 'VinaCore', isSso: false })
      } else {
        localStorage.removeItem('ml_user')
        setUser(null)
      }
    } catch {
      setUser(null)
    } finally {
      setChecked(true)
    }
  }

  useEffect(() => {
    loadSession()
  }, [])

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1'
        } catch {
          return false
        }
      })()
  )

  useEffect(() => {
    if (user) {
      try { sessionStorage.removeItem('vc_sso_retried') } catch {}
      return
    }
    if (!checked) return
    if (!ssoError) {
      startSsoLogin()
      return
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try { sessionStorage.setItem('vc_sso_retried', '1') } catch {}
          startSsoLogin()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch {}
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [checked, user, ssoError])

  const handleLogout = async () => {
    localStorage.removeItem('ml_user')
    const [ssoOut] = await Promise.allSettled([api.ssoLogout(), api.logout()])
    setUser(null)
    const url = ssoOut.status === 'fulfilled' ? (ssoOut.value?.ssoLogoutUrl || ssoOut.value?.data?.ssoLogoutUrl) : null
    if (url) window.location.assign(url)
  }

  if (!checked || (!user && (!ssoError || ssoRetrying))) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', color: '#e2e8f0', padding: 24, textAlign: 'center' }}>
        <div>Đang đồng bộ phiên đăng nhập tập trung MiniSSO...</div>
      </div>
    )
  }

  if (!user) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 24 }}>
        <div className="card" style={{ maxWidth: 420, width: '100%', textAlign: 'center', marginBottom: 0 }}>
          <h2 style={{ margin: '0 0 8px' }}>Hyundai Membership Loyalty</h2>
          <div className="flash err" role="alert" style={{ justifyContent: 'center' }}>Đăng nhập MiniSSO không thành công: {ssoError}</div>
          <div style={{ display: 'grid', gap: 10 }}>
            <button type="button" className="btn" onClick={startSsoLogin}>Đăng nhập qua MiniSSO</button>
          </div>
        </div>
      </div>
    )
  }

  return (
    <VinaPageExportProvider>
      <Routes>
        <Route element={<Shell user={user} ssoInfo={ssoInfo} onLogout={handleLogout} />}>
          <Route path="/" element={<DashboardPage />} />
          <Route path="/crd-members" element={<CrdMembersPage />} />
          <Route path="/members/:memberNo" element={<Member360Page />} />
          <Route path="/crd-cards" element={<CrdCardsPage />} />
          <Route path="/transactions" element={<PointTransactionsPage />} />
          <Route path="/ro-settlements/new" element={<RoSettlementCreatePage />} />
          <Route path="/ro-settlements/:no" element={<RoSettlementDetailPage />} />
          <Route path="/promotions" element={<PromotionsVouchersPage />} />
          <Route path="/promotions/:code" element={<PromotionDetailPage />} />
          <Route path="/reports" element={<ReportsHubPage />} />
          <Route path="/quick-loyalty" element={<QuickLoyaltyPage />} />
          <Route path="/system/about" element={<SystemPortalPage initialTab="about" />} />
          <Route path="/system/contact" element={<SystemPortalPage initialTab="contact" />} />
          <Route path="/system/api-portal" element={<SystemPortalPage initialTab="portal" />} />
          <Route path="/catalog/crd-member-change-info" element={<MemberChangeInfoPage />} />
          <Route path="/catalog/prm-car-new" element={<PromotionsVouchersPage initialTab="carNew" />} />
          <Route path="/catalog/prm-voucher-new-car" element={<PromotionsVouchersPage initialTab="voucherNew" />} />
          <Route path="/catalog/crd-deal-use-promotion" element={<PromotionsVouchersPage initialTab="usePromo" />} />
          <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
          <Route path="*" element={<DashboardPage />} />
        </Route>
      </Routes>
    </VinaPageExportProvider>
  )
}
