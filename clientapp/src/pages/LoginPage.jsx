/**
 * LoginPage.jsx — Cổng đăng nhập tập trung MiniSSO (OAuth2 / OIDC) + fallback nội bộ Hyundai Membership Loyalty.
 * Tuân thủ NĐ 13/2023/NĐ-CP: Đồng thuận chỉ nằm trên trang Đăng ký tập trung, KHÔNG hiển thị trên màn hình Đăng nhập.
 */
import React, { useEffect, useState } from 'react'
import { api } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash } from '../components/UiKit'

/**
 * Trang đăng nhập xác thực tập trung MiniSSO hoặc tài khoản quản trị HTV / Đại lý 3S.
 * @param {{ onLoggedIn: Function, ssoInfo?: object }} props
 */
export default function LoginPage({ onLoggedIn, ssoInfo }) {
  const [userCode, setUserCode] = useState('admin@htv.vn')
  const [password, setPassword] = useState('Admin@123')
  const [demos, setDemos] = useState([])
  const [showPw, setShowPw] = useState(false)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')

  const ssoAuthority = (ssoInfo?.ssoAuthority || 'https://minisso-pw2f.onrender.com').replace(/\/$/, '')
  const returnTo = typeof window !== 'undefined' ? `${window.location.pathname}${window.location.search}` || '/' : '/'
  const ssoLoginHref = `/api/auth/sso/login?returnTo=${encodeURIComponent(returnTo)}`
  const ssoRegisterHref = ssoInfo?.ssoRegisterUrl || `${ssoAuthority}/register`
  const ssoPortalHref = ssoInfo?.ssoPortalUrl || `${ssoAuthority}/portal`

  useEffect(() => {
    api.demoUsers().then(r => setDemos(r.users || [])).catch(() => {})
  }, [])

  const submitLocal = async (e) => {
    e.preventDefault()
    setErr(''); setLoading(true)
    try {
      const res = await api.login({ userCode, password })
      if (res?.user) {
        onLoggedIn(res.user)
      } else {
        setErr('Đăng nhập không thành công.')
      }
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="login-wrap">
      <div className="login-card">
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 16 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 11 }}>
            <div className="brand-mark">HM</div>
            <div>
              <h1 style={{ margin: 0, fontSize: 18, fontWeight: 800, color: 'var(--text)' }}>VinaCore Membership</h1>
              <div className="muted" style={{ fontSize: 12 }}>Hệ thống Khách hàng Thân thiết 3S</div>
            </div>
          </div>
          <span className="pill"><Icon name="shield" size={12} /> Enterprise</span>
        </div>

        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

        <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <a
            href={ssoLoginHref}
            className="btn"
            style={{ width: '100%', padding: '11px 14px', justifyContent: 'center', fontWeight: 700, textDecoration: 'none' }}
          >
            Đăng nhập tập trung qua MiniSSO
          </a>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap', fontSize: 12.5 }}>
            <a href={ssoRegisterHref} target="_blank" rel="noreferrer" style={{ color: 'var(--brand)', fontWeight: 600 }}>
              Đăng ký tài khoản mới →
            </a>
            <a href={ssoPortalHref} className="muted" style={{ textDecoration: 'none' }}>
              ← Cổng Ứng dụng VinaCore
            </a>
          </div>
        </div>

        <details style={{ marginTop: 16, paddingTop: 12, borderTop: '1px solid var(--border)' }}>
          <summary className="muted" style={{ cursor: 'pointer', fontSize: 12.5, fontWeight: 600 }}>
            Đăng nhập nội bộ (Tài khoản quản trị HTV / Đại lý 3S)
          </summary>

          <form onSubmit={submitLocal} style={{ marginTop: 12 }}>
            <div style={{ marginBottom: 10 }}>
              <label htmlFor="login-user">Tài khoản / Email quản trị *</label>
              <input
                id="login-user"
                value={userCode}
                onChange={e => setUserCode(e.target.value)}
                placeholder="admin@htv.vn"
                required
              />
            </div>
            <div style={{ marginBottom: 12 }}>
              <label htmlFor="login-pass">Mật khẩu *</label>
              <div style={{ position: 'relative' }}>
                <input
                  id="login-pass"
                  type={showPw ? 'text' : 'password'}
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  placeholder="••••••••"
                  required
                  style={{ paddingRight: 38 }}
                />
                <button
                  type="button"
                  onClick={() => setShowPw(v => !v)}
                  aria-label={showPw ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  title={showPw ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  style={{ position: 'absolute', right: 6, top: '50%', transform: 'translateY(-50%)', background: 'none', border: 0, cursor: 'pointer', fontSize: 16 }}
                >
                  {showPw ? '🙈' : '👁'}
                </button>
              </div>
            </div>
            <button id="login-submit" type="submit" className="btn ghost" style={{ width: '100%', padding: '9px 14px' }} disabled={loading}>
              {loading ? 'Đang xác thực...' : 'Đăng nhập nội bộ'}
            </button>
          </form>

          {demos.length > 0 && (
            <div style={{ marginTop: 12 }}>
              <div className="muted" style={{ fontSize: 11.5, marginBottom: 6 }}>Tài khoản đăng nhập nhanh:</div>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                {demos.map(u => (
                  <button
                    key={u.userCode}
                    type="button"
                    className="btn gray xs"
                    onClick={() => { setUserCode(u.userCode); setPassword('Admin@123') }}
                  >
                    {u.userCode} {u.dlcpCode ? `(${u.dlcpCode})` : ''}
                  </button>
                ))}
              </div>
            </div>
          )}
        </details>
      </div>
    </div>
  )
}
