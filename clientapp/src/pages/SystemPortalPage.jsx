/**
 * SystemPortalPage.jsx — Cổng Thông tin Hệ thống, Giới thiệu & Liên hệ Hỗ trợ
 * Đóng 100% 3 màn hình còn lại của 2022.7.Loyalty:
 * - About.cshtml (Home/About)
 * - Contact.cshtml (Home/Contact)
 * - Index.cshtml (Home/Index — Cổng WebAPI & Tích hợp DMS)
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { api, fmtNum } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash } from '../components/UiKit'

/**
 * Trang Cổng Thông tin Hệ thống (Giới thiệu, Liên hệ Đại lý 3S & Cổng WebAPI).
 * @param {{ initialTab?: 'about' | 'contact' | 'portal' }} props
 */
export default function SystemPortalPage({ initialTab }) {
  const loc = useLocation()
  const nav = useNavigate()
  const derivedTab = initialTab || (loc.pathname.includes('contact') ? 'contact' : loc.pathname.includes('api-portal') ? 'portal' : 'about')
  const [tab, setTab] = useState(derivedTab)
  const [about, setAbout] = useState(null)
  const [contact, setContact] = useState(null)
  const [portal, setPortal] = useState(null)
  const [dealerQ, setDealerQ] = useState('')
  const [inquiry, setInquiry] = useState({ fullName: '', email: '', dealerCode: 'DL001', subject: '', content: '' })
  const [msg, setMsg] = useState(null)
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    setTab(derivedTab)
  }, [derivedTab])

  useEffect(() => {
    setLoading(true)
    Promise.allSettled([api.systemAbout(), api.systemContact(), api.systemPortal()])
      .then(([a, c, p]) => {
        if (a.status === 'fulfilled') setAbout(a.value)
        if (c.status === 'fulfilled') setContact(c.value)
        if (p.status === 'fulfilled') setPortal(p.value)
      })
      .finally(() => setLoading(false))
  }, [])

  const dealers = useMemo(() => {
    const list = contact?.dealers || []
    const k = dealerQ.trim().toLowerCase()
    if (!k) return list
    return list.filter(d => `${d.dealerCode} ${d.dealerName} ${d.address} ${d.phone}`.toLowerCase().includes(k))
  }, [contact, dealerQ])

  const submitInquiry = async (e) => {
    e.preventDefault()
    setMsg(null)
    try {
      const res = await api.systemContactInquiry(inquiry)
      setMsg({ ok: true, text: res?.data?.message || 'Đã gửi yêu cầu hỗ trợ thành công.' })
      setInquiry({ fullName: '', email: '', dealerCode: 'DL001', subject: '', content: '' })
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    }
  }

  const switchTab = (next) => {
    setTab(next)
    nav(`/system/${next === 'portal' ? 'api-portal' : next}`)
  }

  const provenanceLabel = tab === 'about'
    ? 'port 1:1 About.cshtml — Giới thiệu nền tảng'
    : tab === 'contact'
      ? 'port 1:1 Contact.cshtml — Liên hệ & Tổng đài 3S'
      : 'port 1:1 Index.cshtml — Cổng WebAPI & Tích hợp DMS'

  const screenHref = tab === 'about'
    ? '/screens/about.html'
    : tab === 'contact'
      ? '/screens/contact.html'
      : '/screens/index.html'

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">
              <Icon name={tab === 'about' ? 'info' : tab === 'contact' ? 'phone' : 'globe'} size={18} />
              Thông tin Nền tảng &amp; Cổng Hỗ trợ Đại lý
              <span className="pill">{provenanceLabel}</span>
            </h1>
            <div className="muted">
              Hyundai Membership Loyalty · Tổng quan sản phẩm, danh bạ tổng đài đại lý 3S &amp; tài liệu kết nối WebAPI.
            </div>
          </div>
          <div className="row">
            <a href={screenHref} target="_blank" rel="noreferrer" className="btn ghost sm">Mở bản HTML 1:1 ↗</a>
            <button type="button" className="btn ghost sm" onClick={() => switchTab('about')}>Giới thiệu</button>
            <button type="button" className="btn ghost sm" onClick={() => switchTab('contact')}>Tổng đài 3S</button>
            <button type="button" className="btn ghost sm" onClick={() => switchTab('portal')}>Danh mục WebAPI</button>
          </div>
        </div>

        <div className="tabs">
          <button type="button" id="tab-sys-about" className={`tab-btn ${tab === 'about' ? 'active' : ''}`} onClick={() => switchTab('about')}>
            Giới thiệu Hệ thống (About)
          </button>
          <button type="button" id="tab-sys-contact" className={`tab-btn ${tab === 'contact' ? 'active' : ''}`} onClick={() => switchTab('contact')}>
            Liên hệ &amp; Tổng đài (Contact)
          </button>
          <button type="button" id="tab-sys-portal" className={`tab-btn ${tab === 'portal' ? 'active' : ''}`} onClick={() => switchTab('portal')}>
            Cổng WebAPI &amp; Tích hợp (Index)
          </button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {loading && !about && <div className="muted">Đang tải dữ liệu hệ thống...</div>}

        {tab === 'about' && about && (
          <div>
            <div className="kpi-grid">
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Đại lý 3S đang hoạt động</span><span className="kpi-icon"><Icon name="warehouse" /></span></div>
                <div className="kpi-val">{fmtNum(about.totalDealers)}</div>
                <div className="kpi-sub"><span>Hệ thống đại lý toàn quốc</span><span className="delta-up">Trực tuyến</span></div>
              </div>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Tổng Hội viên Loyalty</span><span className="kpi-icon"><Icon name="users" /></span></div>
                <div className="kpi-val">{fmtNum(about.totalMembers)}</div>
                <div className="kpi-sub"><span>Hồ sơ chuẩn 89 trường</span></div>
              </div>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Thẻ Thành viên phát hành</span><span className="kpi-icon"><Icon name="card" /></span></div>
                <div className="kpi-val">{fmtNum(about.totalCards)}</div>
                <div className="kpi-sub"><span>Phân hạng I · N · S · G · P</span></div>
              </div>
              <div className="kpi">
                <div className="kpi-top"><span className="kpi-label">Chương trình Ưu đãi</span><span className="kpi-icon"><Icon name="gift" /></span></div>
                <div className="kpi-val">{fmtNum(about.activePromotions)}</div>
                <div className="kpi-sub"><span>Đang hiệu lực toàn mạng lưới</span></div>
              </div>
            </div>

            <div className="dl">
              <div className="dl-item"><span className="k">Tên sản phẩm</span><span className="v">{about.productName}</span></div>
              <div className="dl-item"><span className="k">Phiên bản</span><span className="v mono">{about.version}</span></div>
              <div className="dl-item"><span className="k">Đơn vị vận hành</span><span className="v">{about.operatorName}</span></div>
              <div className="dl-item"><span className="k">Chuẩn tương thích</span><span className="v">{about.sourceOrigin}</span></div>
            </div>

            <p style={{ color: 'var(--text-secondary)', lineHeight: 1.7 }}>{about.description}</p>

            <div className="section-h">Năng lực Nghiệp vụ Cốt lõi</div>
            <ul style={{ margin: 0, paddingLeft: 20, lineHeight: 1.9, color: 'var(--text)' }}>
              {(about.coreCapabilities || []).map((c, i) => <li key={i}>{c}</li>)}
            </ul>
          </div>
        )}

        {tab === 'contact' && contact && (
          <div>
            <div className="dl" style={{ marginBottom: 16 }}>
              <div className="dl-item"><span className="k">Tổng đài CSKH</span><span className="v">{contact.hotline}</span></div>
              <div className="dl-item"><span className="k">Email Nghiệp vụ</span><span className="v mono">{contact.supportEmail}</span></div>
              <div className="dl-item"><span className="k">Email Tích hợp DMS</span><span className="v mono">{contact.integrationEmail}</span></div>
              <div className="dl-item"><span className="k">Giờ phục vụ</span><span className="v">{contact.workingHours}</span></div>
              <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Trụ sở chính</span><span className="v">{contact.headquarters}</span></div>
            </div>

            <div className="charts-grid" style={{ gridTemplateColumns: '1.35fr 1fr' }}>
              <div>
                <div className="section-h" style={{ marginTop: 0 }}>
                  <span>Danh bạ Đại lý 3S ({dealers.length})</span>
                  <input
                    style={{ maxWidth: 240 }}
                    placeholder="Lọc mã, tên, địa chỉ đại lý..."
                    value={dealerQ}
                    onChange={e => setDealerQ(e.target.value)}
                  />
                </div>
                <div className="table-wrap">
                  <table>
                    <thead><tr><th>Mã ĐL</th><th>Tên Đại lý</th><th>Điện thoại</th><th>Email</th><th>Trạng thái</th></tr></thead>
                    <tbody>
                      {dealers.map((d, i) => (
                        <tr key={i}>
                          <td className="mono"><b>{d.dealerCode}</b></td>
                          <td><div><b>{d.dealerName}</b></div><div className="muted" style={{ fontSize: 11.5 }}>{d.address}</div></td>
                          <td className="mono">{d.phone}</td>
                          <td className="mono" style={{ fontSize: 11.5 }}>{d.email}</td>
                          <td><span className={`badge ${d.status === 'Hoạt động' ? 'success' : 'dark'}`}>{d.status}</span></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              <div className="card" style={{ background: 'var(--surface-subtle)', marginBottom: 0 }}>
                <div className="section-h" style={{ marginTop: 0 }}>Gửi Yêu cầu Hỗ trợ Kỹ thuật / CSKH</div>
                <form onSubmit={submitInquiry}>
                  <div style={{ marginBottom: 10 }}>
                    <label>Họ và tên *</label>
                    <input value={inquiry.fullName} onChange={e => setInquiry(p => ({ ...p, fullName: e.target.value }))} placeholder="Nguyễn Văn A" required />
                  </div>
                  <div style={{ marginBottom: 10 }}>
                    <label>Email phản hồi *</label>
                    <input type="email" value={inquiry.email} onChange={e => setInquiry(p => ({ ...p, email: e.target.value }))} placeholder="cskh@hyundaidongdo.vn" required />
                  </div>
                  <div style={{ marginBottom: 10 }}>
                    <label>Mã đại lý</label>
                    <input value={inquiry.dealerCode} onChange={e => setInquiry(p => ({ ...p, dealerCode: e.target.value }))} placeholder="DL001" />
                  </div>
                  <div style={{ marginBottom: 10 }}>
                    <label>Chủ đề yêu cầu *</label>
                    <input value={inquiry.subject} onChange={e => setInquiry(p => ({ ...p, subject: e.target.value }))} placeholder="Hỗ trợ đối soát điểm kỳ tháng..." required />
                  </div>
                  <div style={{ marginBottom: 12 }}>
                    <label>Nội dung chi tiết</label>
                    <textarea rows={3} value={inquiry.content} onChange={e => setInquiry(p => ({ ...p, content: e.target.value }))} placeholder="Mô tả tình huống hoặc mã phiếu liên quan..." />
                  </div>
                  <button type="submit" className="btn" style={{ width: '100%' }}>Gửi phiếu hỗ trợ</button>
                </form>
              </div>
            </div>
          </div>
        )}

        {tab === 'portal' && portal && (
          <div>
            <div className="dl" style={{ marginBottom: 16 }}>
              <div className="dl-item"><span className="k">Cổng dịch vụ</span><span className="v">{portal.gatewayTitle}</span></div>
              <div className="dl-item"><span className="k">Môi trường</span><span className="v mono">{portal.environmentName}</span></div>
              <div className="dl-item"><span className="k">Cơ sở dữ liệu</span><span className="v">{portal.databaseProvider}</span></div>
              <div className="dl-item"><span className="k">Tổng phân hệ API</span><span className="v">{portal.registeredEndpoints} phân hệ</span></div>
            </div>

            <div className="section-h">Danh mục API Tích hợp Cốt lõi (DMS &amp; HyundaiMe)</div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Nhóm Nghiệp vụ</th><th>Method</th><th>Endpoint</th><th>Mô tả chức năng</th></tr></thead>
                <tbody>
                  {(portal.directory || []).map((ep, i) => (
                    <tr key={i}>
                      <td><b>{ep.groupName}</b></td>
                      <td><span className={`badge ${ep.method === 'GET' ? 'info' : 'primary'}`}>{ep.method}</span></td>
                      <td className="mono">{ep.endpoint}</td>
                      <td>{ep.description}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
