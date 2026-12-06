/**
 * App.jsx — Khung ứng dụng chính (Enterprise App Shell) cho Hyundai Membership Loyalty.
 * Tích hợp: Menu phân hệ theo nhóm có biểu tượng SVG nét mảnh, Sticky Topbar với Breadcrumb động,
 * Hộp tìm nhanh toàn cục Ctrl+K (CommandPalette) tìm kiếm 80+ phân hệ, và bộ định tuyến React Router.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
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

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Nghiệp vụ Trọng tâm',
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/crd-members', label: 'Hội viên Loyalty', icon: 'users' },
      { to: '/crd-cards', label: 'Thẻ & Xét hạng', icon: 'card' },
      { to: '/transactions', label: 'Tích/Đổi điểm & RO đa dòng', icon: 'wrench' },
      { to: '/promotions', label: 'CT Ưu đãi & Voucher', icon: 'gift' },
      { to: '/reports', label: 'Trung tâm Báo cáo', icon: 'chart', count: 12 },
      { to: '/quick-loyalty', label: 'Loyalty Nhanh & Đổi quà', icon: 'award' },
    ]
  },
  {
    key: 'portal',
    title: 'Thông tin & Cổng API',
    items: [
      { to: '/system/about', label: 'Giới thiệu Hệ thống', icon: 'info' },
      { to: '/system/contact', label: 'Liên hệ & Tổng đài 3S', icon: 'phone' },
      { to: '/system/api-portal', label: 'Cổng WebAPI Tích hợp', icon: 'globe' },
    ]
  }
]

/** Chọn icon SVG phù hợp cho từng nhóm danh mục danh bạ phân hệ. */
function groupIcon(groupTitle = '') {
  if (groupTitle.includes('Hội viên')) return 'users'
  if (groupTitle.includes('Giao dịch')) return 'finance'
  if (groupTitle.includes('Khuyến mãi')) return 'gift'
  if (groupTitle.includes('Báo cáo')) return 'chart'
  if (groupTitle.includes('Xe') || groupTitle.includes('Đại lý')) return 'car'
  if (groupTitle.includes('Hệ thống') || groupTitle.includes('Phân quyền')) return 'shield'
  return 'layers'
}

/**
 * Khung giao diện Shell gồm Sidebar trái, Topbar sticky, Breadcrumb động và Command Palette Ctrl+K.
 * @param {{ user: object, onLogout: Function }} props
 */
function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [openGroups, setOpenGroups] = useState({
    core: true,
    portal: true,
    '2. Hội viên & Thẻ (Crd/Req)': true,
    '3. Giao dịch & Tích điểm': false,
    '4. Khuyến mãi & Voucher': false,
  })
  const loc = useLocation()
  const nav = useNavigate()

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

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries())
      .sort((a, b) => parseInt(a[0], 10) - parseInt(b[0], 10))
      .map(([title, items]) => {
        const icon = groupIcon(title)
        return {
          key: title,
          title,
          items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code, icon }))
        }
      })
  }, [])

  const allGroups = useMemo(() => [...CORE_GROUPS, ...dynamicGroups], [dynamicGroups])

  const paletteItems = useMemo(() => {
    const list = []
    for (const g of allGroups) {
      for (const it of g.items) {
        list.push({ label: it.label, group: g.title, path: it.to })
      }
    }
    return list
  }, [allGroups])

  const activeCrumb = useMemo(() => {
    for (const g of allGroups) {
      const hit = g.items.find(it => it.to === loc.pathname)
      if (hit) return { group: g.title, label: hit.label }
    }
    return { group: 'Hyundai Membership Loyalty', label: 'Bảng điều hành' }
  }, [allGroups, loc.pathname])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }

  const toggleGroup = (k) => setOpenGroups(p => ({ ...p, [k]: !p[k] }))

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="brand-mark">HM</div>
          <div className="brand-info">
            <div className="brand-title">Hyundai Membership</div>
            <div className="brand-sub">Enterprise Loyalty Suite</div>
          </div>
        </div>
        <div className="sidebar-search">
          <input
            placeholder={`Lọc nhanh (${paletteItems.length} phân hệ)...`}
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {allGroups.map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key} className="nav-group">
                <button type="button" className="nav-group-btn" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </button>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <Icon name={it.icon || 'layers'} size={15} />
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <span title={user?.userCode} style={{ color: '#f3f4f6', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', maxWidth: 135, fontWeight: 600 }}>
            {user?.userName || user?.userCode}
          </span>
          <a href="/Home/About" target="_blank" rel="noreferrer">Cổng MVC</a>
          <button type="button" id="btn-logout" onClick={onLogout}>Đăng xuất</button>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <div className="breadcrumb">
              <span>Hyundai Membership Loyalty</span>
              <span>/</span>
              <span>{activeCrumb.group}</span>
              <span>/</span>
              <strong>{activeCrumb.label}</strong>
            </div>
          </div>
          <div className="topbar-right">
            <button type="button" id="btn-cmd-palette" className="cmd-trigger" onClick={() => setCmdOpen(true)} title="Tìm nhanh phân hệ (Ctrl+K)">
              <Icon name="search" size={14} />
              <span>Tìm nhanh phân hệ...</span>
              <span className="kbd">Ctrl+K</span>
            </button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/crd-members')}>+ Hội viên</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>+ Tích điểm / RO</button>
            <button type="button" className="btn sm" onClick={() => nav('/reports')}>Báo cáo</button>
          </div>
        </header>
        <main className="content-body">
          <Outlet />
        </main>
      </div>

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
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
