import React, { useEffect, useState } from 'react'
import { api } from '../api'
import { Flash } from '../components/UiKit'

export default function LoginPage({ onLoggedIn }) {
  const [userCode, setUserCode] = useState('admin@htv.vn')
  const [password, setPassword] = useState('idocNet@123')
  const [demos, setDemos] = useState([])
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    api.demoUsers().then(r => setDemos(r.users || [])).catch(() => {})
  }, [])

  const submit = async (e) => {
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
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 14 }}>
          <div>
            <h1 style={{ margin: 0, fontSize: 22, fontWeight: 800, color: 'var(--primary)' }}>MiniLoyalty</h1>
            <div className="muted" style={{ fontSize: 12.5 }}>Hệ thống Khách hàng Thân thiết · React SPA</div>
          </div>
          <span className="pill">79 Phân hệ 1:1</span>
        </div>

        <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

        <form onSubmit={submit}>
          <div style={{ marginBottom: 12 }}>
            <label>Tài khoản / Email (Sys_User) *</label>
            <input
              id="login-user"
              value={userCode}
              onChange={e => setUserCode(e.target.value)}
              placeholder="admin@htv.vn"
              required
              autoFocus
            />
          </div>
          <div style={{ marginBottom: 16 }}>
            <label>Mật khẩu *</label>
            <input
              id="login-pass"
              type="password"
              value={password}
              onChange={e => setPassword(e.target.value)}
              placeholder="••••••••"
              required
            />
          </div>
          <button id="login-submit" type="submit" className="btn" style={{ width: '100%', padding: '9px 14px' }} disabled={loading}>
            {loading ? 'Đang xác thực...' : 'Đăng nhập hệ thống'}
          </button>
        </form>

        {demos.length > 0 && (
          <div style={{ marginTop: 16, paddingTop: 12, borderTop: '1px solid var(--border)' }}>
            <div className="muted" style={{ fontSize: 11.5, marginBottom: 6 }}>Tài khoản mẫu (mật khẩu: <span className="mono">idocNet@123</span>):</div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
              {demos.map(u => (
                <button
                  key={u.userCode}
                  type="button"
                  className="btn gray xs"
                  onClick={() => { setUserCode(u.userCode); setPassword('idocNet@123') }}
                >
                  {u.userCode} {u.dlcpCode ? `(${u.dlcpCode})` : ''}
                </button>
              ))}
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
