/**
 * App.jsx — Khung ứng dụng 2 tầng cho Hyundai Membership Loyalty.
 * - Top Navbar (#00703c, 56px): Brand Hyundai Membership + 5 Tab phân hệ chính + Ctrl+K + Cổng Khách hàng + User/Đăng xuất.
 * - Sub-Sidebar trái nền trắng (#ffffff, 236px, thu gọn được): hiển thị các mục con của Tab đang chọn + ô lọc nhanh.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import LoginPage from './pages/LoginPage'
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
import './vinacore-ui/styles/vinacore-responsive.css'
import { VinaCopilotDrawer, VinaConsentCheckbox, submitVinaConsent } from './vinacore-ui'

/** Chọn icon SVG nét mảnh phù hợp cho từng nhóm danh bạ phân hệ. */
function groupIcon(groupTitle = '') {
  if (groupTitle.includes('Hội viên')) return 'users'
  if (groupTitle.includes('Giao dịch')) return 'finance'
  if (groupTitle.includes('Khuyến mãi')) return 'gift'
  if (groupTitle.includes('Báo cáo')) return 'chart'
  if (groupTitle.includes('Xe') || groupTitle.includes('Đại lý')) return 'car'
  if (groupTitle.includes('Hệ thống') || groupTitle.includes('Phân quyền')) return 'shield'
  return 'layers'
}

/** Biểu tượng hamburger 3 gạch cho nút thu gọn/mở rộng sub-sidebar. */
function HamburgerIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <line x1="3" y1="6" x2="21" y2="6" />
      <line x1="3" y1="12" x2="21" y2="12" />
      <line x1="3" y1="18" x2="21" y2="18" />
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
    topTabs: [
      { key: 'overview', label: 'Tổng quan', icon: 'dashboard', defaultPath: '/' },
      { key: 'tier1', label: '1. Hội viên & Chính sách', icon: 'card', defaultPath: '/crd-members' },
      { key: 'tier2', label: '2. Tích RO & E-Voucher', icon: 'gift', defaultPath: '/transactions?tab=ro' },
      { key: 'tier3', label: '3. Duyệt 4 mắt & Bù trừ', icon: 'finance', defaultPath: '/reports?id=biLiability' },
      { key: 'tier4', label: '4. FIFO, BI & Master', icon: 'chart', defaultPath: '/transactions?tab=fifo' },
    ],
    tiers: [
      {
        key: 'tier1',
        tierNo: 1,
        phase: 'input',
        title: 'Tầng 1 · Hội viên & Chính sách Thẻ',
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
        title: 'Tầng 2 · Tích điểm RO & E-Voucher',
        items: [
          { to: '/transactions?tab=ro', label: 'Tích điểm Lệnh Xưởng (RO)', icon: 'wrench' },
          { to: '/promotions?tab=usePromo', label: 'Đổi điểm & Áp E-Voucher', icon: 'gift' },
          { to: '/promotions?tab=memberVc', label: 'Voucher Hội viên', icon: 'award' },
          { to: '/quick-loyalty', label: 'Loyalty Nhanh & Đổi quà', icon: 'award' },
          { to: '/transactions?tab=batch', label: 'Tích điểm Mua xe & Sinh nhật', icon: 'car' },
        ],
      },
      {
        key: 'tier3',
        tierNo: 3,
        phase: 'approve',
        title: 'Tầng 3 · Kiểm soát 4 mắt & Bù trừ',
        items: [
          { to: '/transactions?tab=tx', label: 'Sổ cái & Đảo bút toán 4 mắt', icon: 'shield' },
          { to: '/catalog/crd-member-change-info', label: 'Duyệt Đổi thông tin Hội viên', icon: 'users' },
          { to: '/reports?id=biLiability', label: 'Bù trừ Chéo & Công nợ ĐL', icon: 'finance' },
          { to: '/reports?id=summary', label: 'Tổng hợp Đối soát Kỳ', icon: 'chart' },
        ],
      },
      {
        key: 'tier4',
        tierNo: 4,
        phase: 'done',
        title: 'Tầng 4 · Tuổi điểm FIFO, BI & Master',
        items: [
          { to: '/transactions?tab=fifo', label: 'Tuổi điểm FIFO & Lô điểm', icon: 'layers' },
          { to: '/reports', label: 'Trung tâm 13 Báo cáo BI', icon: 'chart', count: 13 },
          { to: '/system/api-portal', label: 'Cổng WebAPI Tích hợp', icon: 'globe' },
          { to: '/system/about', label: 'Giới thiệu & Tổng đài 3S', icon: 'info' },
        ],
      },
    ],
    masterGroups,
  }
}

/**
 * Khung giao diện Shell 2 tầng MiniLoyalty: Topbar xanh #00703c với 5 Tab + Left Sub-Sidebar nền trắng thu gọn được.
 * @param {{ user: object, onLogout: Function }} props
 */
function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [collapsed, setCollapsed] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [consentOpen, setConsentOpen] = useState(false)
  const [consentVal, setConsentVal] = useState({ consentProfileAndLogin: true, consentPreferencesAndAiHistory: true })
  const [consentMsg, setConsentMsg] = useState('')
  const loc = useLocation()
  const nav = useNavigate()
  const [masterOpen, setMasterOpen] = useState(() => loc.pathname.startsWith('/catalog/'))

  useEffect(() => {
    setMobileNavOpen(false)
    if (loc.pathname.startsWith('/catalog/')) setMasterOpen(true)
  }, [loc.pathname])

  const { topTabs, tiers, masterGroups } = useMemo(() => buildProcessTiers(), [])

  const findTabForPath = (pathname, search = '') => {
    if (pathname === '/') return 'overview'
    for (const tier of tiers) {
      if (tier.items.some(it => it.to !== '/' && isLinkMatched(it.to, { pathname, search }))) {
        return tier.key
      }
    }
    if (pathname.startsWith('/catalog/')) return 'tier4'
    if (pathname.startsWith('/reports')) return search.includes('id=biLiability') || search.includes('id=summary') ? 'tier3' : 'tier4'
    if (pathname.startsWith('/transactions')) return search.includes('tab=fifo') ? 'tier4' : search.includes('tab=tx') ? 'tier3' : 'tier2'
    if (pathname.startsWith('/promotions') || pathname.startsWith('/quick-loyalty')) return search.includes('tab=promo') || search.includes('tab=voucherNew') ? 'tier1' : 'tier2'
    if (pathname.startsWith('/crd-')) return 'tier1'
    return 'overview'
  }

  const [activeTab, setActiveTab] = useState(() => findTabForPath(loc.pathname, loc.search))

  useEffect(() => {
    setActiveTab(findTabForPath(loc.pathname, loc.search))
  }, [loc.pathname, loc.search, tiers])

  useEffect(() => {
    const onKey = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(o => !o)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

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

  const currentTab = useMemo(
    () => topTabs.find(t => t.key === activeTab) || topTabs[0],
    [topTabs, activeTab]
  )

  const activeCrumb = useMemo(() => {
    for (const tier of tiers) {
      const hit = tier.items.find(it => isLinkMatched(it.to, loc))
      if (hit) return { tab: tier.title, section: tier.title, label: hit.label }
    }
    for (const g of masterGroups) {
      const hit = g.items.find(it => loc.pathname === it.to)
      if (hit) return { tab: 'Danh mục Master', section: g.title, label: hit.label }
    }
    return { tab: currentTab.label, section: '', label: 'Bảng điều hành' }
  }, [tiers, masterGroups, loc, currentTab.label])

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

  const handleSelectTab = (tab) => {
    setActiveTab(tab.key)
    if (tab.key === 'tier4') setMasterOpen(true)
    setNavQuery('')
    nav(tab.defaultPath)
  }

  return (
    <div className="ml-shell">
      <header className="ml-topbar">
        <div className="row" style={{ gap: 8, flexWrap: 'nowrap', flexShrink: 0 }}>
          <button type="button" className="ml-mobile-toggle" onClick={() => setMobileNavOpen(o => !o)} aria-label="Mở menu">
            <HamburgerIcon />
          </button>
          <NavLink to="/" className="ml-brand">
            <div className="ml-brand-mark">HM</div>
            <div>
              <div className="ml-brand-name">Hyundai Membership</div>
              <div className="ml-brand-sub">Enterprise Loyalty Suite</div>
            </div>
          </NavLink>
        </div>

        <nav className="ml-top-tabs" aria-label="Phân hệ chính">
          {topTabs.map(tab => (
            <button
              key={tab.key}
              type="button"
              data-tab={tab.key}
              className={`ml-top-tab ${activeTab === tab.key ? 'active' : ''}`}
              onClick={() => handleSelectTab(tab)}
            >
              <Icon name={tab.icon} size={15} />
              <span>{tab.label}</span>
            </button>
          ))}
        </nav>

        <div className="ml-top-right">
          <button
            type="button"
            id="btn-cmd-palette"
            className="ml-top-btn"
            onClick={() => setCmdOpen(true)}
            title="Tìm nhanh phân hệ (Ctrl+K)"
          >
            <Icon name="search" size={14} />
            <span className="ml-top-label">Tìm nhanh</span>
            <span className="ml-kbd">Ctrl+K</span>
          </button>

          <a
            href="https://minisso.onrender.com/customer"
            target="_blank"
            rel="noreferrer"
            className="ml-top-btn"
            title="Mở Cổng Khách hàng Hyundai Membership"
          >
            <Icon name="globe" size={14} />
            <span className="ml-top-label">Cổng KH</span>
          </a>

          <span className="ml-user-badge" title={user?.userCode}>
            {user?.userName || user?.userCode}
          </span>

          <button type="button" id="btn-logout" className="ml-top-btn" onClick={onLogout}>
            Đăng xuất
          </button>
        </div>
      </header>

      <div className="ml-body">
        {mobileNavOpen && <div className="mobile-nav-backdrop" onClick={() => setMobileNavOpen(false)} />}
        <aside className={`ml-sidebar ${collapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Menu phân hệ con">
          <div className="ml-sidebar-head">
            <span className="ml-sidebar-title">Quy trình 4 Tầng · Loyalty</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                id="btn-sidebar-toggle"
                className="ml-collapse-btn"
                onClick={() => setCollapsed(c => !c)}
                aria-label={collapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
                title={collapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
              >
                <HamburgerIcon />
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
              const showMaster = tier.key === 'tier4' && (masterOpen || Boolean(q) || loc.pathname.startsWith('/catalog/'))
              const masterMatchCount = masterGroups.reduce((acc, g) => acc + filterItems(g.items).length, 0)
              if (visible.length === 0 && !(tier.key === 'tier4' && masterMatchCount > 0)) return null
              const isTierActive = activeTab === tier.key
              return (
                <div key={tier.key} className={`ml-tier-block ${isTierActive ? 'tier-active' : ''}`}>
                  <div className={`ml-tier-head tier-phase-${tier.phase}`} title={tier.title}>
                    <span className="ml-tier-no">{tier.tierNo}</span>
                    <span className="ml-tier-name">{tier.title.replace(/^Tầng \d+ · /, '')}</span>
                  </div>
                  {visible.map(it => {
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
                  {tier.key === 'tier4' && (
                    <>
                      <button
                        type="button"
                        className="ml-master-toggle"
                        onClick={() => setMasterOpen(o => !o)}
                        aria-expanded={showMaster}
                      >
                        <span>Danh mục Master ({CATALOG_REGISTRY.length})</span>
                        <span>{showMaster ? '▴' : '▾'}</span>
                      </button>
                      {showMaster && masterGroups.map(sec => {
                        const mVis = filterItems(sec.items)
                        if (mVis.length === 0) return null
                        return (
                          <div key={sec.title}>
                            <div className="ml-subsec-title">{sec.title}</div>
                            {mVis.map(it => (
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
            <span>{totalTabItems} chức năng</span>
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
              <strong>{activeCrumb.label}</strong>
            </div>
            <div className="row">
              <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyXlsx().catch(e => alert(e.message))}>Xuất Excel (.xlsx)</button>
              <button type="button" className="btn ghost sm" onClick={() => api.exportLoyaltyPdf().catch(e => alert(e.message))}>In / Tải PDF</button>
              <button type="button" className="btn ghost sm" onClick={() => nav('/crd-members')}>+ Hội viên</button>
              <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>+ Tích điểm / RO</button>
              <button type="button" className="btn ghost sm" onClick={() => { setConsentMsg(''); setConsentOpen(true) }}>NĐ 13/2023</button>
              <button type="button" className="btn sm" onClick={() => nav('/reports')}>Báo cáo</button>
            </div>
          </div>

          <main className="content-body">
            <Outlet />
          </main>
        </div>
      </div>

      {consentOpen && (
        <div className="modal-bg top" onClick={() => setConsentOpen(false)}>
          <div className="modal" role="dialog" aria-modal="true" aria-label="Đồng thuận NĐ 13/2023" onClick={e => e.stopPropagation()}>
            <div className="modal-head">
              <h2>Quản lý Đồng thuận Dữ liệu Cá nhân (NĐ 13/2023)</h2>
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
            </div>
            <div className="modal-body" style={{ display: 'grid', gap: 12 }}>
              <div className="muted">Hội viên / Quản trị viên: <strong>{user?.userName || user?.userCode}</strong></div>
              {consentMsg && <div className="flash ok" role="status"><span>{consentMsg}</span></div>}
              <VinaConsentCheckbox
                consentProfileAndLogin={consentVal.consentProfileAndLogin}
                consentPreferencesAndAiHistory={consentVal.consentPreferencesAndAiHistory}
                onChange={setConsentVal}
              />
            </div>
            <div className="modal-foot">
              <button type="button" className="btn gray sm" onClick={() => setConsentOpen(false)}>Đóng</button>
              <button
                type="button"
                className="btn sm"
                disabled={!consentVal.consentProfileAndLogin}
                onClick={async () => {
                  try {
                    await submitVinaConsent('', {
                      userId: user?.userCode || 'loyalty-user',
                      email: user?.email || (String(user?.userCode || '').includes('@') ? user.userCode : `${user?.userCode || 'user'}@loyalty.vn`),
                      fullName: user?.userName || user?.userCode || 'Loyalty User',
                      role: user?.position || 'Loyalty',
                      systemCode: 'MiniLoyalty',
                      consentProfileAndLogin: consentVal.consentProfileAndLogin,
                      consentPreferencesAndAiHistory: consentVal.consentPreferencesAndAiHistory
                    })
                    setConsentMsg('Đã lưu cập nhật đồng thuận NĐ 13/2023.')
                  } catch (ex) {
                    setConsentMsg(ex?.message || 'Lỗi lưu đồng thuận.')
                  }
                }}
              >
                Lưu đồng thuận
              </button>
            </div>
          </div>
        </div>
      )}

      <VinaCopilotDrawer
        key={user?.userCode || 'loyalty'}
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

/**
 * Component gốc quản lý trạng thái đăng nhập và định tuyến toàn bộ hệ thống.
 */
export default function App() {
  const [user, setUser] = useState(() => {
    try {
      const raw = localStorage.getItem('ml_user')
      return raw ? JSON.parse(raw) : null
    } catch { return null }
  })

  const handleLogin = (u) => {
    localStorage.setItem('ml_user', JSON.stringify(u))
    setUser(u)
  }

  const handleLogout = () => {
    localStorage.removeItem('ml_user')
    setUser(null)
  }

  if (!user) {
    return <LoginPage onLoggedIn={handleLogin} />
  }

  return (
    <Routes>
      <Route element={<Shell user={user} onLogout={handleLogout} />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/crd-members" element={<CrdMembersPage />} />
        <Route path="/crd-cards" element={<CrdCardsPage />} />
        <Route path="/transactions" element={<PointTransactionsPage />} />
        <Route path="/promotions" element={<PromotionsVouchersPage />} />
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
  )
}
