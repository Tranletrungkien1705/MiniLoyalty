/**
 * MemberChangeInfoPage.jsx — Quản lý Đề nghị thay đổi thông tin & hủy thẻ hội viên.
 * Hỗ trợ thanh lọc thu gọn, ngăn kéo chi tiết, quy trình duyệt 2 bước (Duyệt A → Hoàn tất F / Từ chối).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { api, fmtDateTime } from '../api'
import { CollapsibleFilterBar, DetailDrawer, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, RankBadge, StatusBadge } from '../components/UiKit'

const CHANGE_STEPS = ['Khởi tạo', 'Duyệt cấp 1 (A)', 'Hoàn tất cập nhật (F)']
function changeStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH') return 3
  if (s === 'APPROVE') return 2
  if (s === 'PENDING') return 1
  return 0
}

export default function MemberChangeInfoPage() {
  const [rows, setRows] = useState([])
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [filter, setFilter] = useState({
    RequestNo: '', MemberNo: '', CarNo: '', DLCPCode: '', RequestStatus: '', CreateDTimeUTCFrom: '', CreateDTimeUTCTo: ''
  })
  const [detail, setDetail] = useState(null)
  const [showCreate, setShowCreate] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const activeCount = useMemo(
    () => Object.values(filter).filter(v => v !== '' && v !== null && v !== undefined).length,
    [filter]
  )

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const clean = {}
      for (const [k, v] of Object.entries(f)) if (v) clean[k] = v
      const r = await api.memberChangeSearch(clean)
      const list = r.data?.lst_Crd_MemberChangeInfo || r.data?.dataList || r.lst_Crd_MemberChangeInfo || []
      setRows(list)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [])

  const openDetail = async (reqNo) => {
    try {
      const r = await api.memberChangeByRequest(reqNo)
      setDetail(r.data)
    } catch (e) { flash(false, e.message) }
  }

  const doAction = async (reqNo, act) => {
    try {
      if (act === 'approve') await api.memberChangeApprove({ RequestNo: reqNo, RemarkHTV: 'Đã duyệt cấp 1' })
      else if (act === 'finish') await api.memberChangeFinish({ RequestNo: reqNo, RemarkHTV: 'Đã hoàn tất cập nhật' })
      else if (act === 'reject') await api.memberChangeReject({ RequestNo: reqNo, RemarkHTV: 'Từ chối đề nghị' })
      else if (act === 'delete') await api.memberChangeDelete({ RequestNo: reqNo })
      flash(true, `Đã xử lý đề nghị ${reqNo} thành công!`)
      setDetail(null)
      load(filter)
    } catch (e) { flash(false, e.message) }
  }

  const pagedRows = useMemo(() => {
    const start = (page - 1) * pageSize
    return rows.slice(start, start + pageSize)
  }, [rows, page, pageSize])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Đề nghị thay đổi thông tin hội viên</h1>
            <div className="muted">Quản lý đề nghị cập nhật hồ sơ hoặc hủy thẻ hội viên theo quy trình phê duyệt 2 cấp</div>
          </div>
          <div className="row">
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => api.exportTableXlsx({
                title: 'Đề nghị thay đổi thông tin hội viên',
                sheetName: 'ChangeInfo',
                fileName: 'de-nghi-doi-thong-tin.xlsx',
                columns: [
                  { header: 'Số đề nghị', key: 'requestNo', width: 20 },
                  { header: 'Mã HV', key: 'memberNo', width: 16 },
                  { header: 'Tên HV', key: 'cm_MemberName', width: 24 },
                  { header: 'Biển số', key: 'cm_CarNo', width: 14 },
                  { header: 'Đại lý YC', key: 'dlCodeRequest', width: 14 },
                  { header: 'Loại', key: 'requestType', width: 16 },
                  { header: 'Trạng thái', key: 'requestStatus', width: 14 }
                ],
                rows
              }).catch(e => flash(false, e.message))}
            >Xuất Excel (.xlsx)</button>
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => api.exportTablePdf({
                title: 'Đề nghị thay đổi thông tin hội viên',
                subtitle: `Tổng cộng ${rows.length} đề nghị`,
                fileName: 'de-nghi-doi-thong-tin.pdf',
                columns: [
                  { header: 'Số đề nghị', key: 'requestNo', width: 18 },
                  { header: 'Mã HV', key: 'memberNo', width: 14 },
                  { header: 'Tên HV', key: 'cm_MemberName', width: 22 },
                  { header: 'Đại lý', key: 'dlCodeRequest', width: 12 },
                  { header: 'Loại', key: 'requestType', width: 15 },
                  { header: 'Trạng thái', key: 'requestStatus', width: 14 }
                ],
                rows
              }).catch(e => flash(false, e.message))}
            >In / Tải PDF</button>
            <button type="button" id="btn-new-change-req" className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo đề nghị đổi TT</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <CollapsibleFilterBar
          title="Điều kiện tra cứu đề nghị thay đổi thông tin"
          activeCount={activeCount}
          onSearch={() => load(filter)}
          onReset={() => {
            const nf = { RequestNo: '', MemberNo: '', CarNo: '', DLCPCode: '', RequestStatus: '', CreateDTimeUTCFrom: '', CreateDTimeUTCTo: '' }
            setFilter(nf); load(nf)
          }}
        >
          <div><label>Số đề nghị</label><input value={filter.RequestNo} onChange={e => setFilter({ ...filter, RequestNo: e.target.value })} placeholder="YCDT-..." /></div>
          <PickerField label="Mã hội viên" type="activeMember" value={filter.MemberNo} onChange={v => setFilter({ ...filter, MemberNo: v })} />
          <div><label>Biển số xe</label><input value={filter.CarNo} onChange={e => setFilter({ ...filter, CarNo: e.target.value })} placeholder="30A-..." /></div>
          <PickerField label="Đại lý đề nghị" type="dealer" value={filter.DLCPCode} onChange={v => setFilter({ ...filter, DLCPCode: v })} />
          <div>
            <label>Trạng thái</label>
            <select value={filter.RequestStatus} onChange={e => setFilter({ ...filter, RequestStatus: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="PENDING">Chờ duyệt</option>
              <option value="APPROVE">Đã duyệt (A)</option>
              <option value="FINISH">Hoàn tất (F)</option>
              <option value="CANCEL">Từ chối / Đã hủy</option>
            </select>
          </div>
          <div><label>Ngày tạo từ</label><input type="date" value={filter.CreateDTimeUTCFrom} onChange={e => setFilter({ ...filter, CreateDTimeUTCFrom: e.target.value })} /></div>
          <div><label>Đến ngày</label><input type="date" value={filter.CreateDTimeUTCTo} onChange={e => setFilter({ ...filter, CreateDTimeUTCTo: e.target.value })} /></div>
        </CollapsibleFilterBar>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Số đề nghị</th><th>Hội viên</th><th>Xe / SĐT</th><th>Đại lý đề nghị</th>
                <th>Loại đề nghị</th><th>Người duyệt (A / F)</th><th>Trạng thái</th><th>Thao tác duyệt</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={8} rows={5} />}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có đề nghị thay đổi thông tin.</td></tr>}
              {!loading && pagedRows.map(r => (
                <tr key={r.requestNo} className="clickable" onClick={() => openDetail(r.requestNo)}>
                  <td>
                    <button type="button" className="code-link" onClick={e => { e.stopPropagation(); openDetail(r.requestNo) }}>{r.requestNo}</button>
                    <div className="muted mono" style={{ fontSize: 11 }}>{fmtDateTime(r.createDTimeUTC)}</div>
                  </td>
                  <td>
                    <div className="mono"><b>{r.memberNo}</b></div>
                    <div className="muted" style={{ fontSize: 11.5 }}>{r.cm_MemberName || '—'}</div>
                  </td>
                  <td>
                    <div className="mono">{r.cm_CarNo || '—'}</div>
                    <div className="muted" style={{ fontSize: 11.5 }}>{r.cm_PhoneNo || '—'}</div>
                  </td>
                  <td className="mono">{r.dlCodeRequest}</td>
                  <td><span className="pill">{r.requestType}</span></td>
                  <td style={{ fontSize: 12 }}>
                    <div>A: {r.approveBy || '—'}</div>
                    <div className="muted">F: {r.finishBy || '—'}</div>
                  </td>
                  <td><StatusBadge value={r.requestStatus} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row" style={{ gap: 4 }}>
                      {r.requestStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn info xs" onClick={() => doAction(r.requestNo, 'approve')}>Duyệt A</button>
                          <button type="button" className="btn warning xs" onClick={() => doAction(r.requestNo, 'reject')}>Từ chối</button>
                          <button type="button" className="btn danger xs" onClick={() => doAction(r.requestNo, 'delete')}>Xóa</button>
                        </>
                      )}
                      {r.requestStatus === 'APPROVE' && (
                        <>
                          <button type="button" className="btn success xs" onClick={() => doAction(r.requestNo, 'finish')}>Hoàn tất F</button>
                          <button type="button" className="btn warning xs" onClick={() => doAction(r.requestNo, 'reject')}>Từ chối</button>
                        </>
                      )}
                      {(r.requestStatus === 'CANCEL') && (
                        <button type="button" className="btn danger xs" onClick={() => doAction(r.requestNo, 'delete')}>Xóa</button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={page} pageSize={pageSize} total={rows.length} onPage={setPage} onPageSize={ps => { setPageSize(ps); setPage(1) }} />
      </div>

      {detail && (
        <DetailDrawer
          title={`Chi tiết Đề nghị — ${detail.crd_MemberChangeInfo?.requestNo}`}
          subtitle={`${detail.crd_MemberChangeInfo?.memberNo} · ${detail.crd_MemberChangeInfo?.cm_MemberName || ''}`}
          narrow
          onClose={() => setDetail(null)}
          headerExtra={
            <div className="row" style={{ gap: 6 }}>
              {detail.crd_MemberChangeInfo?.requestStatus === 'PENDING' && (
                <>
                  <button type="button" className="btn info sm" onClick={() => doAction(detail.crd_MemberChangeInfo.requestNo, 'approve')}>Duyệt A</button>
                  <button type="button" className="btn warning sm" onClick={() => doAction(detail.crd_MemberChangeInfo.requestNo, 'reject')}>Từ chối</button>
                </>
              )}
              {detail.crd_MemberChangeInfo?.requestStatus === 'APPROVE' && (
                <>
                  <button type="button" className="btn success sm" onClick={() => doAction(detail.crd_MemberChangeInfo.requestNo, 'finish')}>Hoàn tất cập nhật F</button>
                  <button type="button" className="btn warning sm" onClick={() => doAction(detail.crd_MemberChangeInfo.requestNo, 'reject')}>Từ chối</button>
                </>
              )}
            </div>
          }
        >
          <WorkflowStepper steps={CHANGE_STEPS} currentIdx={changeStepIndex(detail.crd_MemberChangeInfo?.requestStatus)} />
          <div className="dl">
            <div className="dl-item"><span className="k">Số đề nghị</span><span className="v mono">{detail.crd_MemberChangeInfo?.requestNo}</span></div>
            <div className="dl-item"><span className="k">Mã hội viên</span><span className="v mono">{detail.crd_MemberChangeInfo?.memberNo}</span></div>
            <div className="dl-item"><span className="k">Họ tên HV</span><span className="v">{detail.crd_MemberChangeInfo?.cm_MemberName || '—'}</span></div>
            <div className="dl-item"><span className="k">Loại đề nghị</span><span className="v"><span className="pill">{detail.crd_MemberChangeInfo?.requestType}</span></span></div>
            <div className="dl-item"><span className="k">Đại lý đề nghị</span><span className="v mono">{detail.crd_MemberChangeInfo?.dlCodeRequest}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={detail.crd_MemberChangeInfo?.requestStatus} /></span></div>
            <div className="dl-item"><span className="k">Người duyệt A / Ngày</span><span className="v">{detail.crd_MemberChangeInfo?.approveBy || '—'} ({fmtDateTime(detail.crd_MemberChangeInfo?.approveDTimeUTC)})</span></div>
            <div className="dl-item"><span className="k">Người duyệt F / Ngày</span><span className="v">{detail.crd_MemberChangeInfo?.finishBy || '—'} ({fmtDateTime(detail.crd_MemberChangeInfo?.finishDTimeUTC)})</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Ghi chú</span><span className="v">{detail.crd_MemberChangeInfo?.remarkHTV || detail.crd_MemberChangeInfo?.remark || '—'}</span></div>
          </div>

          <div className="section-h">Chi tiết trường đề nghị thay đổi ({(detail.lst_Crd_MemberChangeInfoDtl || []).length})</div>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Trường thông tin</th><th>Giá trị cũ</th><th>Giá trị mới</th><th>Trạng thái</th><th>Ghi chú</th></tr></thead>
              <tbody>
                {(detail.lst_Crd_MemberChangeInfoDtl || []).map((d, i) => (
                  <tr key={i}>
                    <td className="mono"><b>{d.columnCode}</b></td>
                    <td className="muted">{d.columnValueOld || '—'}</td>
                    <td style={{ fontWeight: 700, color: 'var(--brand)' }}>{d.columnValueNew || '—'}</td>
                    <td><StatusBadge value={d.requestDtlStatus} /></td>
                    <td>{d.remark || '—'}</td>
                  </tr>
                ))}
                {(detail.lst_Crd_MemberChangeInfoDtl || []).length === 0 && (
                  <tr><td colSpan={5} className="center muted">Đề nghị hủy thẻ hội viên (không có dòng thay đổi cột).</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </DetailDrawer>
      )}

      {showCreate && (
        <CreateChangeRequestModal
          onClose={() => setShowCreate(false)}
          onSaved={() => { setShowCreate(false); flash(true, 'Đã tạo đề nghị thay đổi thông tin thành công!'); load(filter) }}
        />
      )}
    </div>
  )
}

function CreateChangeRequestModal({ onClose, onSaved }) {
  const [cols, setCols] = useState([])
  const [f, setF] = useState({ MemberNo: 'HV000007', DLCodeRequest: 'DL001', RequestType: 'CHANGEINFO', Remark: '' })
  const [dtls, setDtls] = useState([{ ColumnCode: 'PhoneNo', ColumnValueNew: '', Remark: '' }])
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    api.memberChangeColumns()
      .then(r => setCols(r.data?.lst_Crd_MemberColumnChange || []))
      .catch(() => {})
  }, [])

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      await api.memberChangeSave({
        ...f,
        Lst_Crd_MemberChangeInfoDtl: f.RequestType === 'CHANGEINFO'
          ? dtls.filter(d => d.ColumnCode && d.ColumnValueNew)
          : []
      })
      onSaved()
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo Đề nghị thay đổi thông tin hội viên"
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="mc-create-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu đề nghị'}</button>
        </>
      }
    >
      <form id="mc-create-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <PickerField label="Hội viên" type="activeMember" required value={f.MemberNo} onChange={v => setF({ ...f, MemberNo: v })} />
          <PickerField label="Đại lý đề nghị" type="dealer" required value={f.DLCodeRequest} onChange={v => setF({ ...f, DLCodeRequest: v })} />
          <div>
            <label>Loại đề nghị</label>
            <select value={f.RequestType} onChange={e => setF({ ...f, RequestType: e.target.value })}>
              <option value="CHANGEINFO">Đổi thông tin hội viên</option>
              <option value="CANCELMEMBER">Hủy thẻ hội viên</option>
            </select>
          </div>
          <div><label>Ghi chú</label><input value={f.Remark} onChange={e => setF({ ...f, Remark: e.target.value })} /></div>
        </div>

        {f.RequestType === 'CHANGEINFO' && (
          <div>
            <div className="section-h">
              <span>Danh sách trường thay đổi ({dtls.length})</span>
              <button type="button" className="btn ghost xs" onClick={() => setDtls(p => [...p, { ColumnCode: cols[0]?.columnCode || 'MemAddress', ColumnValueNew: '', Remark: '' }])}>+ Thêm dòng</button>
            </div>
            <div className="table-wrap">
              <table>
                <thead><tr><th>Trường thông tin *</th><th>Giá trị mới *</th><th>Ghi chú</th><th style={{ width: 60 }}>Xóa</th></tr></thead>
                <tbody>
                  {dtls.map((d, i) => (
                    <tr key={i}>
                      <td>
                        <select value={d.ColumnCode} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, ColumnCode: e.target.value } : x))}>
                          {cols.length > 0 ? cols.map(c => <option key={c.columnCode} value={c.columnCode}>{c.columnName} ({c.columnCode})</option>) : (
                            <>
                              <option value="PhoneNo">Số điện thoại (PhoneNo)</option>
                              <option value="MemberName">Họ và tên (MemberName)</option>
                              <option value="MemAddress">Địa chỉ (MemAddress)</option>
                              <option value="CarNo">Biển số xe (CarNo)</option>
                            </>
                          )}
                        </select>
                      </td>
                      <td><input value={d.ColumnValueNew} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, ColumnValueNew: e.target.value } : x))} required /></td>
                      <td><input value={d.Remark} onChange={e => setDtls(p => p.map((x, idx) => idx === i ? { ...x, Remark: e.target.value } : x))} /></td>
                      <td><button type="button" className="btn danger xs" disabled={dtls.length <= 1} onClick={() => setDtls(p => p.filter((_, idx) => idx !== i))}>×</button></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </form>
    </Modal>
  )
}
