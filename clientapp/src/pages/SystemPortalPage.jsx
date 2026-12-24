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
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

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

  const [sent, setSent] = useState([])
  const loadSent = () => api.systemContactInquiries().then(r => setSent(Array.isArray(r) ? r : [])).catch(() => {})
  useEffect(() => { loadSent() }, [])

  const submitInquiry = async (e) => {
    e.preventDefault()
    setMsg(null)
    try {
      const res = await api.systemContactInquiry(inquiry)
      setMsg({ ok: true, text: res?.data?.message || 'Đã gửi yêu cầu hỗ trợ thành công.' })
      setInquiry({ fullName: '', email: '', dealerCode: 'DL001', subject: '', content: '' })
      loadSent()
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    }
  }

  const switchTab = (next) => {
    setTab(next)
    nav(`/system/${next === 'portal' ? 'api-portal' : next}`)
  }

  const provenanceLabel = tab === 'about'
    ? 'Giới thiệu nền tảng'
    : tab === 'contact'
      ? 'Liên hệ & Tổng đài 3S'
      : 'Cổng WebAPI & Tích hợp DMS'

  const aboutRows = about ? [
    { item: 'Sản phẩm', val: about.productName },
    { item: 'Phiên bản', val: about.version },
    { item: 'Đơn vị vận hành', val: about.operatorName },
    { item: 'Đại lý 3S hoạt động', val: about.totalDealers },
    { item: 'Tổng Hội viên', val: about.totalMembers },
    { item: 'Thẻ phát hành', val: about.totalCards },
    { item: 'CT Ưu đãi hiệu lực', val: about.activePromotions },
  ] : []

  useVinaPageExport({
    label: provenanceLabel,
    onExcel: () => {
      if (tab === 'contact') {
        return api.exportTableXlsx({
          title: 'DANH BẠ ĐẠI LÝ 3S & TỔNG ĐÀI HỖ TRỢ LOYALTY',
          sheetName: 'DaiLy3S',
          fileName: 'danh-ba-dai-ly-3s.xlsx',
          columns: [
            { header: 'Mã ĐL', key: 'dealerCode', width: 14 },
            { header: 'Tên Đại lý', key: 'dealerName', width: 28 },
            { header: 'Địa chỉ', key: 'address', width: 34 },
            { header: 'Điện thoại', key: 'phone', width: 16 },
            { header: 'Email', key: 'email', width: 24 },
            { header: 'Trạng thái', key: 'status', width: 14 }
          ],
          rows: dealers
        })
      }
      if (tab === 'portal') {
        return api.exportTableXlsx({
          title: 'DANH MỤC CỔNG WEBAPI & TÍCH HỢP DMS',
          sheetName: 'WebApiPortal',
          fileName: 'danh-muc-webapi-loyalty.xlsx',
          columns: [
            { header: 'Nhóm nghiệp vụ', key: 'groupName', width: 24 },
            { header: 'Method', key: 'method', width: 10 },
            { header: 'Endpoint', key: 'endpoint', width: 36 },
            { header: 'Mô tả chức năng', key: 'description', width: 42 }
          ],
          rows: portal?.directory || []
        })
      }
      return api.exportTableXlsx({
        title: 'THÔNG TIN NỀN TẢNG VINACORE MEMBERSHIP LOYALTY',
        sheetName: 'ThongTinHeThong',
        fileName: 'thong-tin-nen-tang-loyalty.xlsx',
        columns: [
          { header: 'Hạng mục', key: 'item', width: 28 },
          { header: 'Giá trị / Thông số', key: 'val', width: 46 }
        ],
        rows: aboutRows
      })
    },
    onPdf: () => {
      if (tab === 'contact') {
        return api.exportTablePdf({
          title: 'DANH BẠ ĐẠI LÝ 3S & TỔNG ĐÀI HỖ TRỢ LOYALTY',
          subtitle: `${dealers.length} đại lý 3S`,
          fileName: 'danh-ba-dai-ly-3s.pdf',
          columns: [
            { header: 'Mã ĐL', key: 'dealerCode', width: 12 },
            { header: 'Tên Đại lý', key: 'dealerName', width: 28 },
            { header: 'Điện thoại', key: 'phone', width: 15 },
            { header: 'Email', key: 'email', width: 24 },
            { header: 'Trạng thái', key: 'status', width: 14 }
          ],
          rows: dealers
        })
      }
      if (tab === 'portal') {
        return api.exportTablePdf({
          title: 'DANH MỤC CỔNG WEBAPI & TÍCH HỢP DMS',
          subtitle: `${(portal?.directory || []).length} API cốt lõi`,
          fileName: 'danh-muc-webapi-loyalty.pdf',
          columns: [
            { header: 'Nhóm', key: 'groupName', width: 20 },
            { header: 'Method', key: 'method', width: 10 },
            { header: 'Endpoint', key: 'endpoint', width: 34 },
            { header: 'Mô tả', key: 'description', width: 36 }
          ],
          rows: portal?.directory || []
        })
      }
      return api.exportTablePdf({
        title: 'THÔNG TIN NỀN TẢNG VINACORE MEMBERSHIP LOYALTY',
        subtitle: 'Giới thiệu hệ thống & số liệu tổng quan',
        fileName: 'thong-tin-nen-tang-loyalty.pdf',
        columns: [
          { header: 'Hạng mục', key: 'item', width: 30 },
          { header: 'Giá trị / Thông số', key: 'val', width: 48 }
        ],
        rows: aboutRows
      })
    }
  }, [tab, provenanceLabel, dealers, portal, about])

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
              VinaCore Membership Loyalty · Tổng quan sản phẩm, danh bạ tổng đài đại lý 3S &amp; tài liệu kết nối WebAPI.
            </div>
          </div>
          <div className="row">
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
                    <input type="email" value={inquiry.email} onChange={e => setInquiry(p => ({ ...p, email: e.target.value }))} placeholder="cskh@vinacoredongdo.vn" required />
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
                {sent.length > 0 && (
                  <div className="table-wrap" style={{ marginTop: 14 }}>
                    <table>
                      <thead><tr><th>Mã phiếu</th><th>Người gửi</th><th>Nội dung</th></tr></thead>
                      <tbody>{sent.map(x => <tr key={x.ticketCode}><td className="mono">{x.ticketCode}</td><td>{x.fullName}<br />{x.email}</td><td><b>{x.subject}</b><br />{x.content}</td></tr>)}</tbody>
                    </table>
                  </div>
                )}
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

            <div className="section-h">Danh mục API Tích hợp Cốt lõi (DMS &amp; VinaCore App)</div>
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
