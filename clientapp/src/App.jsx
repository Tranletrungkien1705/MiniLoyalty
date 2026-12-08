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

/**
 * Xây dựng cây 5 Top-Level Tabs theo cấu trúc 2 tầng Enterprise từ route trọng tâm & CATALOG_REGISTRY.
 */
function buildTopTabs() {
  const byGroup = new Map()
  for (const m of CATALOG_REGISTRY) {
    if (!byGroup.has(m.group)) byGroup.set(m.group, [])
    byGroup.get(m.group).push(m)
  }

  const mapCatalog = (items, filterFn) =>
    (items || [])
      .filter(m => (filterFn ? filterFn(m) : true))
      .map(m => ({
        to: `/catalog/${m.id}`,
        label: m.title,
        sub: m.code,
        icon: groupIcon(m.group)
      }))

  const grpMembers = byGroup.get('2. Hội viên & Thẻ (Crd/Req)') || []
  const grpTx = byGroup.get('3. Giao dịch & Tích điểm') || []
  const grpPromo = byGroup.get('4. Khuyến mãi & Voucher') || []
  const grpPolicy = byGroup.get('5. Chính sách & Tham số') || []
  const grpDealer = byGroup.get('6. Đại lý, KH & Ánh xạ') || []
  const grpReport = byGroup.get('7. Báo cáo & Đối soát (Rpt*)') || []
  const grpSystem = byGroup.get('8. Hệ thống, Phân quyền & Inos') || []
  const grpCarGeo = byGroup.get('9. Danh mục Xe & Địa bàn') || []

  const roModule = grpTx.find(m => m.id === 'crd-deal-ser-ro')

  return [
    {
      key: 'overview',
      label: 'Tổng quan',
      icon: 'dashboard',
      defaultPath: '/',
      sections: [
        {
          title: 'Điều hành & Loyalty nhanh',
          items: [
            { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
            { to: '/quick-loyalty', label: 'Loyalty Nhanh & Đổi quà', icon: 'award' }
          ]
        },
        {
          title: 'Thông tin & Cổng API',
          items: [
            { to: '/system/about', label: 'Giới thiệu Hệ thống', icon: 'info' },
            { to: '/system/contact', label: 'Liên hệ & Tổng đài 3S', icon: 'phone' },
            { to: '/system/api-portal', label: 'Cổng WebAPI Tích hợp', icon: 'globe' }
          ]
        }
      ]
    },
    {
      key: 'members',
      label: 'Thẻ hội viên',
      icon: 'card',
      defaultPath: '/crd-members',
      sections: [
        {
          title: 'Nghiệp vụ Thẻ & Điểm',
          items: [
            { to: '/crd-members', label: 'Hội viên Loyalty', icon: 'users' },
            { to: '/crd-cards', label: 'Thẻ & Xét hạng', icon: 'card' },
            { to: '/transactions', label: 'Tích/Đổi điểm & RO đa dòng', icon: 'wrench' }
          ]
        },
        {
          title: 'Hội viên, Thẻ & Đặc cách',
          items: mapCatalog(grpMembers)
        },
        {
          title: 'Giao dịch Tích / Tiêu điểm',
          items: mapCatalog(grpTx, m => m.id !== 'crd-deal-ser-ro')
        }
      ]
    },
    {
      key: 'promotions',
      label: 'Chương trình ưu đãi',
      icon: 'gift',
      defaultPath: '/promotions',
      sections: [
        {
          title: 'Ưu đãi, Voucher & Quyết toán RO',
          items: [
            { to: '/promotions', label: 'CT Ưu đãi & Voucher', icon: 'gift' },
            ...(roModule
              ? [{ to: `/catalog/${roModule.id}`, label: 'Quyết toán RO (Crd_DealSerRO)', sub: roModule.code, icon: 'wrench' }]
              : []),
            ...mapCatalog(grpPromo)
          ]
        }
      ]
    },
    {
      key: 'admin',
      label: 'Danh mục Master',
      icon: 'settings',
      defaultPath: '/catalog/mst-card-type',
      sections: [
        {
          title: 'Danh mục Master cốt lõi',
          items: [
            { to: '/catalog/mst-card-type', label: 'Hạng thẻ (Mst_CardType)', sub: 'Mst_CardType', icon: 'card' },
            { to: '/catalog/mst-dealer-cp', label: 'Đại lý 3S (Mst_DealerCP)', sub: 'Mst_DealerCP', icon: 'car' },
            { to: '/catalog/mst-customer', label: 'Khách hàng (Mst_Customer)', sub: 'Mst_Customer', icon: 'users' },
            { to: '/catalog/mst-customer-group', label: 'Nhóm KH (Mst_CustomerGroup)', sub: 'Mst_CustomerGroup', icon: 'users' },
            { to: '/catalog/mst-car-brand', label: 'Nhãn hiệu xe (Mst_CarBrand)', sub: 'Mst_CarBrand', icon: 'car' },
            { to: '/catalog/mst-car-model', label: 'Dòng xe (Mst_CarModel)', sub: 'Mst_CarModel', icon: 'car' },
            { to: '/catalog/mst-promotion-program', label: 'CT Ưu đãi (Mst_PromotionProgram)', sub: 'Mst_PromotionProgram', icon: 'gift' },
            { to: '/catalog/mst-rank-policy', label: 'CS Xếp hạng (Mst_RankPolicy)', sub: 'Mst_RankPolicy', icon: 'shield' },
            { to: '/catalog/mst-province', label: 'Tỉnh/Thành phố (Mst_Province)', sub: 'Mst_Province', icon: 'layers' },
            { to: '/catalog/mst-district', label: 'Quận/Huyện (Mst_District)', sub: 'Mst_District', icon: 'layers' },
            { to: '/catalog/mst-ward', label: 'Phường/Xã (Mst_Ward)', sub: 'Mst_Ward', icon: 'layers' },
          ]
        },
        { title: 'Chính sách & Tham số (Mst_*)', items: mapCatalog(grpPolicy) },
        { title: 'Đại lý, KH & Ánh xạ', items: mapCatalog(grpDealer) },
        { title: 'Hệ thống & Phân quyền (Sys_*)', items: mapCatalog(grpSystem) },
        { title: 'Xe & Địa bàn (Mst_*)', items: mapCatalog(grpCarGeo) }
      ]
    },
    {
      key: 'reports',
      label: 'Báo cáo',
      icon: 'chart',
      defaultPath: '/reports',
      sections: [
        {
          title: 'Trung tâm Báo cáo BI & Đối soát',
          items: [
            { to: '/reports', label: 'BI Nghĩa vụ Điểm & 12 Báo cáo', icon: 'chart', count: 13 },
            ...mapCatalog(grpReport)
          ]
        }
      ]
    }
  ]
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

  useEffect(() => { setMobileNavOpen(false) }, [loc.pathname])

  const topTabs = useMemo(() => buildTopTabs(), [])

  const findTabForPath = (pathname) => {
    for (const tab of topTabs) {
      for (const sec of tab.sections) {
        if (sec.items.some(it => it.to === pathname)) return tab.key
      }
    }
    return 'overview'
  }

  const [activeTab, setActiveTab] = useState(() => findTabForPath(loc.pathname))

  useEffect(() => {
    const owner = findTabForPath(loc.pathname)
    setActiveTab(owner)
  }, [loc.pathname, topTabs])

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
    for (const tab of topTabs) {
      for (const sec of tab.sections) {
        for (const it of sec.items) {
          list.push({ label: it.label, group: tab.label, path: it.to })
        }
      }
    }
    return list
  }, [topTabs])

  const currentTab = useMemo(
    () => topTabs.find(t => t.key === activeTab) || topTabs[0],
    [topTabs, activeTab]
  )

  const activeCrumb = useMemo(() => {
    for (const tab of topTabs) {
      for (const sec of tab.sections) {
        const hit = sec.items.find(it => it.to === loc.pathname)
        if (hit) return { tab: tab.label, section: sec.title, label: hit.label }
      }
    }
    return { tab: currentTab.label, section: '', label: 'Bảng điều hành' }
  }, [topTabs, loc.pathname, currentTab.label])

  const totalTabItems = useMemo(
    () => currentTab.sections.reduce((acc, s) => acc + s.items.length, 0),
    [currentTab]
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
            <span className="ml-sidebar-title">{currentTab.label}</span>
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
            {currentTab.sections.map(sec => {
              const visible = filterItems(sec.items)
              if (visible.length === 0) return null
              return (
                <div key={sec.title}>
                  {currentTab.sections.length > 1 && (
                    <div className="ml-subsec-title">{sec.title}</div>
                  )}
                  {visible.map(it => (
                    <NavLink
                      key={it.to}
                      to={it.to}
                      end={it.end}
                      title={it.label}
                      onClick={() => setMobileNavOpen(false)}
                      className={({ isActive }) => `ml-sublink ${isActive ? 'active' : ''}`}
                    >
                      <Icon name={it.icon || 'layers'} size={15} />
                      <span className="ml-sublink-label">{it.label}</span>
                      {it.count !== undefined && <span className="ml-sublink-badge">{it.count}</span>}
                    </NavLink>
                  ))}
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
