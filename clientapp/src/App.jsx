import React, { useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import LoginPage from './pages/LoginPage'
import DashboardPage from './pages/DashboardPage'
import CrdMembersPage from './pages/CrdMembersPage'
import CrdCardsPage from './pages/CrdCardsPage'
import PointTransactionsPage from './pages/PointTransactionsPage'
import PromotionsVouchersPage from './pages/PromotionsVouchersPage'
import ReportsHubPage from './pages/ReportsHubPage'
import QuickLoyaltyPage from './pages/QuickLoyaltyPage'
import GenericModulePage from './pages/GenericModulePage'

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Nghiệp vụ Cốt lõi (Đa dòng & Popup)',
    items: [
      { to: '/', label: 'Tổng quan Loyalty', end: true },
      { to: '/crd-members', label: 'Hội viên Loyalty (Crd_Member)' },
      { to: '/crd-cards', label: 'Thẻ & Xét hạng (Crd_Card)' },
      { to: '/transactions', label: 'Tích/Đổi điểm & RO đa dòng' },
      { to: '/promotions', label: 'CT Ưu đãi & Voucher' },
      { to: '/reports', label: 'Trung tâm Báo cáo (Rpt*)', count: 12 },
      { to: '/quick-loyalty', label: 'Loyalty nhanh (/api/v1)' },
    ]
  }
]

function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [openGroups, setOpenGroups] = useState({
    core: true,
    '2. Hội viên & Thẻ (Crd/Req)': true,
    '3. Giao dịch & Tích điểm': false,
    '4. Khuyến mãi & Voucher': false,
  })
  const loc = useLocation()
  const nav = useNavigate()

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries())
      .sort((a, b) => parseInt(a[0], 10) - parseInt(b[0], 10))
      .map(([title, items]) => ({
        key: title,
        title,
        items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code }))
      }))
  }, [])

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
          <h1>MiniLoyalty</h1>
          <span>React SPA</span>
        </div>
        <div className="sidebar-search">
          <input
            placeholder={`Tìm nhanh (${CATALOG_REGISTRY.length} phân hệ)...`}
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {[...CORE_GROUPS, ...dynamicGroups].map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key}>
                <div className="nav-group-title" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </div>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="cnt">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <span title={user?.userCode} style={{ color: '#e2e8f0', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', maxWidth: 130 }}>
            {user?.userName || user?.userCode}
          </span>
          <a href="/Legacy">Razor cũ</a>
          <button type="button" id="btn-logout" onClick={onLogout}>Đăng xuất</button>
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div className="topbar-title">
            <span>Hệ thống Khách hàng Thân thiết MiniLoyalty</span>
            <span className="pill">{loc.pathname}</span>
          </div>
          <div className="topbar-actions">
            <button type="button" className="btn ghost sm" onClick={() => nav('/crd-members')}>+ Hội viên</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/transactions')}>+ Tích điểm / RO</button>
            <button type="button" className="btn ghost sm" onClick={() => nav('/promotions')}>CT Ưu đãi</button>
            <button type="button" className="btn sm" onClick={() => nav('/reports')}>Báo cáo</button>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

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
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
