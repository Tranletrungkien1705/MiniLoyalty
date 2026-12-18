/**
 * RoutingFormsPage.jsx — Định tuyến Tiền thẩm định theo Hạng thẻ, Phân công Round-Robin có trọng số
 * và Chuỗi Tự động Phục hồi No-Show / Voucher hết hạn / Hội viên ít tương tác.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { api, fmtDateTime, fmtNum } from '../api'
import { SkeletonRows } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, RankBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'

function StatusPill({ value }) {
  const s = String(value || '').toUpperCase()
  const map = {
    ASSIGNED: ['info', 'Đã phân công'],
    IN_PROGRESS: ['primary', 'Đang chăm sóc'],
    COMPLETED: ['success', 'Hoàn tất'],
    SCHEDULED: ['info', 'Đã đặt lịch'],
    NOSHOW: ['danger', 'Vắng mặt (No-Show)'],
    RECOVERY_QUEUED: ['warning', 'Đang phục hồi'],
    REENGAGED: ['primary', 'Đã tái tương tác'],
    RECOVERED: ['success', 'Đã phục hồi'],
    CLOSED: ['dark', 'Đã đóng'],
    HIGH: ['danger', 'Ưu tiên Cao'],
    MEDIUM: ['warning', 'Trung bình'],
    NORMAL: ['secondary', 'Tiêu chuẩn'],
  }
  const [cls, text] = map[s] || ['secondary', value || '—']
  return <span className={`badge ${cls}`}>{text}</span>
}

function KindBadge({ kind }) {
  const k = String(kind || '').toUpperCase()
  if (k === 'BOOKING_NOSHOW') return <span className="badge danger">Lịch hẹn / No-Show</span>
  if (k === 'EXPIRED_VOUCHER') return <span className="badge warning">Voucher hết hạn</span>
  if (k === 'IDLE_MEMBER') return <span className="badge info">Hội viên ít tương tác</span>
  return <span className="badge secondary">{kind}</span>
}

export default function RoutingFormsPage() {
  const [tab, setTab] = useState('forms')
  const [msg, setMsg] = useState(null)
  const [forms, setForms] = useState([])
  const [policies, setPolicies] = useState([])
  const [queue, setQueue] = useState([])
  const [reeng, setReeng] = useState({ totalCount: 0, scheduledCount: 0, noShowRecoveryCount: 0, expiredVoucherCount: 0, idleMemberCount: 0, recoveredCount: 0, items: [] })
  const [loading, setLoading] = useState(false)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadAll = async () => {
    setLoading(true)
    try {
      const [fRes, pRes, qRes, rRes] = await Promise.all([
        api.routingForms(),
        api.assignmentPolicies(),
        api.assignmentQueue(),
        api.reengagementQueue(),
      ])
      setForms(fRes?.items || [])
      setPolicies(pRes?.items || [])
      setQueue(qRes?.items || [])
      setReeng(rRes || { items: [] })
    } catch (e) {
      flash(false, e.message || 'Không thể tải dữ liệu định tuyến CSKH.')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    loadAll()
  }, [])

  useVinaPageExport({
    label: tab === 'noshow' ? 'Hàng đợi Phục hồi No-Show & Voucher' : 'Hàng đợi Phân công CSKH Round-Robin',
    onExcel: () => api.exportTableXlsx({
      title: tab === 'noshow' ? 'HÀNG ĐỢI PHỤC HỒI NO-SHOW & TÁI TƯƠNG TÁC' : 'HÀNG ĐỢI PHÂN CÔNG CSKH ROUND-ROBIN',
      sheetName: tab === 'noshow' ? 'PhucHoiNoShow' : 'PhanCongCSKH',
      fileName: tab === 'noshow' ? 'phuc-hoi-noshow-reengagement.xlsx' : 'phan-cong-cskh-roundrobin.xlsx',
      columns: tab === 'noshow'
        ? [
            { header: 'Mã', key: 'code', width: 16 },
            { header: 'Loại', key: 'kind', width: 18 },
            { header: 'Mã HV', key: 'memberNo', width: 14 },
            { header: 'Hội viên', key: 'memberName', width: 24 },
            { header: 'SĐT', key: 'phoneNo', width: 14 },
            { header: 'Kênh', key: 'recoveryChannel', width: 14 },
            { header: 'Bước', key: 'recoveryStep', width: 8, align: 'right' },
            { header: 'Trạng thái', key: 'status', width: 18 },
          ]
        : [
            { header: 'Mã phiếu', key: 'ticketCode', width: 18 },
            { header: 'Mã HV', key: 'memberNo', width: 14 },
            { header: 'Hội viên', key: 'memberName', width: 24 },
            { header: 'Hạng thẻ', key: 'cardTypeUse', width: 10 },
            { header: 'Phân loại', key: 'qualificationTier', width: 18 },
            { header: 'Cố vấn phụ trách', key: 'advisorName', width: 24 },
            { header: 'Trạng thái', key: 'status', width: 14 },
          ],
      rows: tab === 'noshow' ? (reeng.items || []) : queue,
    }),
    onPdf: () => api.exportTablePdf({
      title: tab === 'noshow' ? 'BÁO CÁO PHỤC HỒI NO-SHOW & VOUCHER HẾT HẠN' : 'BÁO CÁO PHÂN CÔNG CSKH ROUND-ROBIN',
      subtitle: tab === 'noshow' ? `${(reeng.items || []).length} hồ sơ phục hồi` : `${queue.length} lượt phân công`,
      fileName: tab === 'noshow' ? 'phuc-hoi-noshow.pdf' : 'phan-cong-cskh.pdf',
      columns: tab === 'noshow'
        ? [
            { header: 'Mã', key: 'code', width: 14 },
            { header: 'Loại', key: 'kind', width: 16 },
            { header: 'Hội viên', key: 'memberName', width: 24 },
            { header: 'Kênh', key: 'recoveryChannel', width: 12 },
            { header: 'Trạng thái', key: 'status', width: 16 },
          ]
        : [
            { header: 'Phiếu', key: 'ticketCode', width: 16 },
            { header: 'Hội viên', key: 'memberName', width: 24 },
            { header: 'Phân loại', key: 'qualificationTier', width: 16 },
            { header: 'Cố vấn', key: 'advisorName', width: 22 },
            { header: 'Trạng thái', key: 'status', width: 14 },
          ],
      rows: tab === 'noshow' ? (reeng.items || []) : queue,
      orientation: 'landscape',
    }),
  }, [tab, queue, reeng])

  return (
    <div>
      <div className="kpi-mini-grid">
        <div className="kpi-mini">
          <div className="k">Biểu mẫu định tuyến</div>
          <div className="v">{fmtNum(forms.length)}</div>
        </div>
        <div className="kpi-mini">
          <div className="k">Chính sách Round-Robin</div>
          <div className="v">{fmtNum(policies.length)}</div>
        </div>
        <div className="kpi-mini">
          <div className="k">Lượt phân công CSKH</div>
          <div className="v">{fmtNum(queue.length)}</div>
        </div>
        <div className="kpi-mini">
          <div className="k">Đang phục hồi No-Show / VC</div>
          <div className="v">{fmtNum((reeng.noShowRecoveryCount || 0) + (reeng.expiredVoucherCount || 0))}</div>
        </div>
        <div className="kpi-mini">
          <div className="k">Đã phục hồi thành công</div>
          <div className="v">{fmtNum(reeng.recoveredCount || 0)}</div>
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Định tuyến Hội viên, Round-Robin CSKH &amp; Phục hồi No-Show</h1>
            <div className="muted">Tiền thẩm định theo hạng thẻ I/N/S/G/P, xoay vòng cố vấn có trọng số (Weighted Round-Robin) và tái kích hoạt voucher hết hạn</div>
          </div>
          <button type="button" className="btn ghost sm" onClick={loadAll} disabled={loading}>
            {loading ? 'Đang tải...' : 'Làm mới'}
          </button>
        </div>

        <div className="tabs">
          <button type="button" id="tab-routing-forms" className={`tab-btn ${tab === 'forms' ? 'active' : ''}`} onClick={() => setTab('forms')}>
            Biểu mẫu Định tuyến ({forms.length})
          </button>
          <button type="button" id="tab-round-robin" className={`tab-btn ${tab === 'roundrobin' ? 'active' : ''}`} onClick={() => setTab('roundrobin')}>
            Round-Robin CSKH ({policies.length})
          </button>
          <button type="button" id="tab-assignment-queue" className={`tab-btn ${tab === 'queue' ? 'active' : ''}`} onClick={() => setTab('queue')}>
            Hàng đợi Phân công ({queue.length})
          </button>
          <button type="button" id="tab-noshow-recovery" className={`tab-btn ${tab === 'noshow' ? 'active' : ''}`} onClick={() => setTab('noshow')}>
            Phục hồi No-Show &amp; Voucher ({(reeng.items || []).length})
          </button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {tab === 'forms' && <RoutingFormBuilder forms={forms} policies={policies} flash={flash} onReload={loadAll} />}
        {tab === 'roundrobin' && <RoundRobinConfig policies={policies} flash={flash} onReload={loadAll} />}
        {tab === 'queue' && <AssignmentQueuePage queue={queue} loading={loading} />}
        {tab === 'noshow' && <NoShowWorkflow reeng={reeng} loading={loading} flash={flash} onReload={loadAll} />}
      </div>
    </div>
  )
}

function RoutingFormBuilder({ forms, policies, flash, onReload }) {
  const [showCreate, setShowCreate] = useState(false)
  const [evalForm, setEvalForm] = useState(null)
  const [evalReq, setEvalReq] = useState({ MemberNo: 'HV000001', CardTypeUse: 'P', PointAvail: 3200, IssueCategory: '', AutoAssign: true })
  const [evalResult, setEvalResult] = useState(null)
  const [busy, setBusy] = useState(false)

  const [newForm, setNewForm] = useState({
    Code: '',
    Name: '',
    Description: '',
    DefaultPolicyId: policies[0]?.id || 1,
    RuleName: 'Ưu tiên Hạng Vàng / Bạch kim',
    CardTypes: 'P,G',
    MinPoints: 1500,
    QualificationTier: 'VIP_PRIORITY',
    Priority: 'HIGH',
  })

  const createForm = async (e) => {
    e.preventDefault()
    if (!newForm.Name.trim()) return flash(false, 'Vui lòng nhập tên biểu mẫu định tuyến.')
    setBusy(true)
    try {
      await api.routingFormSave({
        Code: newForm.Code || undefined,
        Name: newForm.Name,
        Description: newForm.Description,
        DefaultPolicyId: Number(newForm.DefaultPolicyId) || (policies[0]?.id || 1),
        IsActive: true,
        Rules: [
          {
            ruleName: newForm.RuleName,
            cardTypes: newForm.CardTypes.split(',').map(s => s.trim()).filter(Boolean),
            minPoints: Number(newForm.MinPoints) || 0,
            qualificationTier: newForm.QualificationTier,
            priority: newForm.Priority,
            targetPolicyId: Number(newForm.DefaultPolicyId) || (policies[0]?.id || 1),
          },
        ],
      })
      flash(true, 'Đã lưu biểu mẫu định tuyến mới!')
      setShowCreate(false)
      onReload()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const runEvaluate = async () => {
    if (!evalForm) return
    setBusy(true)
    try {
      const res = await api.routingFormEvaluate(evalForm.id, {
        memberNo: evalReq.MemberNo || undefined,
        cardTypeUse: evalReq.CardTypeUse,
        pointAvail: Number(evalReq.PointAvail) || 0,
        issueCategory: evalReq.IssueCategory || undefined,
        autoAssign: evalReq.AutoAssign,
      })
      setEvalResult(res)
      if (res.assignment) {
        flash(true, `Đã định tuyến & phân công cho ${res.assignment.advisorName}!`)
        onReload()
      }
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div>
      <div className="toolbar">
        <span style={{ fontWeight: 700 }}>Biểu mẫu Tiền thẩm định theo Hạng thẻ &amp; Điểm</span>
        <span className="sp" />
        <button type="button" id="btn-new-routing-form" className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo biểu mẫu định tuyến</button>
      </div>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead>
            <tr>
              <th>Mã</th>
              <th>Tên biểu mẫu</th>
              <th>Quy tắc tiền thẩm định</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {forms.map(f => (
              <tr key={f.id}>
                <td className="mono"><b>{f.code}</b></td>
                <td>
                  <div><b>{f.name}</b></div>
                  <div className="muted" style={{ fontSize: 11.5 }}>{f.description || '—'}</div>
                </td>
                <td>
                  {(f.rules || []).map((r, idx) => (
                    <div key={idx} style={{ fontSize: 12, marginBottom: 3 }}>
                      <span className="badge info" style={{ marginRight: 6 }}>{r.qualificationTier}</span>
                      <span>{r.ruleName}</span>
                    </div>
                  ))}
                  {(!f.rules || f.rules.length === 0) && <span className="muted">Mặc định</span>}
                </td>
                <td><span className={`badge ${f.isActive ? 'success' : 'dark'}`}>{f.isActive ? 'Đang bật' : 'Tạm tắt'}</span></td>
                <td>
                  <button
                    type="button"
                    className="btn xs"
                    onClick={() => { setEvalForm(f); setEvalResult(null) }}
                  >
                    Chạy thử &amp; Định tuyến
                  </button>
                </td>
              </tr>
            ))}
            {forms.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có biểu mẫu định tuyến.</td></tr>}
          </tbody>
        </table>
      </div>

      {showCreate && (
        <Modal
          title="Tạo Biểu mẫu Định tuyến Tiền thẩm định"
          size="wide"
          onClose={() => setShowCreate(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setShowCreate(false)}>Đóng</button>
              <button type="submit" form="rf-create-form" className="btn" disabled={busy}>{busy ? 'Đang lưu...' : 'Lưu biểu mẫu'}</button>
            </>
          }
        >
          <form id="rf-create-form" onSubmit={createForm}>
            <div className="form-grid">
              <div><label>Mã biểu mẫu</label><input value={newForm.Code} onChange={e => setNewForm({ ...newForm, Code: e.target.value })} placeholder="RF-VIP-CUSTOM" /></div>
              <div><label>Tên biểu mẫu *</label><input value={newForm.Name} onChange={e => setNewForm({ ...newForm, Name: e.target.value })} placeholder="Định tuyến Hội viên Bảo hành" required /></div>
              <div>
                <label>Chính sách Round-Robin mặc định</label>
                <select value={newForm.DefaultPolicyId} onChange={e => setNewForm({ ...newForm, DefaultPolicyId: e.target.value })}>
                  {policies.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
                </select>
              </div>
              <div><label>Tên quy tắc ưu tiên</label><input value={newForm.RuleName} onChange={e => setNewForm({ ...newForm, RuleName: e.target.value })} /></div>
              <div><label>Hạng thẻ áp dụng (phẩy)</label><input value={newForm.CardTypes} onChange={e => setNewForm({ ...newForm, CardTypes: e.target.value })} placeholder="P,G" /></div>
              <div><label>Điểm khả dụng tối thiểu</label><input type="number" value={newForm.MinPoints} onChange={e => setNewForm({ ...newForm, MinPoints: e.target.value })} /></div>
              <div><label>Nhãn phân loại (Tier)</label><input value={newForm.QualificationTier} onChange={e => setNewForm({ ...newForm, QualificationTier: e.target.value })} /></div>
              <div>
                <label>Độ ưu tiên</label>
                <select value={newForm.Priority} onChange={e => setNewForm({ ...newForm, Priority: e.target.value })}>
                  <option value="HIGH">HIGH — Cao</option>
                  <option value="MEDIUM">MEDIUM — Trung bình</option>
                  <option value="NORMAL">NORMAL — Chuẩn</option>
                </select>
              </div>
            </div>
            <div><label>Mô tả</label><input value={newForm.Description} onChange={e => setNewForm({ ...newForm, Description: e.target.value })} /></div>
          </form>
        </Modal>
      )}

      {evalForm && (
        <Modal
          title={`Kiểm thử Định tuyến: ${evalForm.name}`}
          size="wide"
          onClose={() => setEvalForm(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setEvalForm(null)}>Đóng</button>
              <button type="button" id="btn-run-evaluate-routing" className="btn" disabled={busy} onClick={runEvaluate}>
                {busy ? 'Đang đánh giá...' : 'Đánh giá & Điều phối Round-Robin'}
              </button>
            </>
          }
        >
          <div className="form-grid" style={{ marginBottom: 12 }}>
            <PickerField label="Chọn Hội viên" type="activeMember" value={evalReq.MemberNo} onChange={v => setEvalReq({ ...evalReq, MemberNo: v })} />
            <div>
              <label>Hạng thẻ</label>
              <select value={evalReq.CardTypeUse} onChange={e => setEvalReq({ ...evalReq, CardTypeUse: e.target.value })}>
                <option value="P">P — Bạch kim</option><option value="G">G — Vàng</option>
                <option value="S">S — Bạc</option><option value="N">N — Xe mới</option><option value="I">I — Tiêu chuẩn</option>
              </select>
            </div>
            <div><label>Điểm khả dụng</label><input type="number" value={evalReq.PointAvail} onChange={e => setEvalReq({ ...evalReq, PointAvail: e.target.value })} /></div>
            <div><label>Nhóm yêu cầu</label><input value={evalReq.IssueCategory} onChange={e => setEvalReq({ ...evalReq, IssueCategory: e.target.value })} placeholder="NOSHOW / VOUCHER_EXPIRED" /></div>
          </div>
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, marginBottom: 12, cursor: 'pointer' }}>
            <input type="checkbox" checked={evalReq.AutoAssign} onChange={e => setEvalReq({ ...evalReq, AutoAssign: e.target.checked })} />
            <span>Tự động phân công cố vấn Round-Robin và ghi vào hàng đợi</span>
          </label>

          {evalResult && (
            <div style={{ padding: 12, borderRadius: 10, border: '1px solid #a7f3d0', background: '#ecfdf5' }}>
              <div><b>Quy tắc khớp:</b> {evalResult.matchedRuleName}</div>
              <div style={{ marginTop: 4 }}>
                <b>Phân loại:</b> <span className="badge info">{evalResult.qualificationTier}</span>{' '}
                <StatusPill value={evalResult.priority} />
              </div>
              {evalResult.assignment && (
                <div style={{ marginTop: 6 }}>
                  <b>Cố vấn được chọn:</b> {evalResult.assignment.advisorName} ({evalResult.assignment.advisorUserCode}) · Trọng số: {evalResult.assignment.advisorWeight} · Phiếu: <span className="mono">{evalResult.assignment.queueItem?.ticketCode}</span>
                </div>
              )}
            </div>
          )}
        </Modal>
      )}
    </div>
  )
}

function RoundRobinConfig({ policies, flash, onReload }) {
  const [busyId, setBusyId] = useState(null)
  const [editing, setEditing] = useState(null)
  const [testMemberNo, setTestMemberNo] = useState('HV000007')

  const triggerNext = async (policyId) => {
    setBusyId(policyId)
    try {
      const res = await api.roundRobinNext({
        policyId,
        memberNo: testMemberNo || undefined,
        reason: 'Phân công xoay vòng có trọng số từ bảng cấu hình Round-Robin',
      })
      flash(true, res.message)
      onReload()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusyId(null)
    }
  }

  const saveWeights = async () => {
    if (!editing) return
    setBusyId(editing.id)
    try {
      await api.assignmentPolicySave({
        id: editing.id,
        code: editing.code,
        name: editing.name,
        strategy: editing.strategy,
        description: editing.description,
        isActive: editing.isActive,
        advisors: editing.advisors.map(a => ({
          userCode: a.userCode,
          displayName: a.displayName,
          department: a.department,
          tierSpecialty: a.tierSpecialty,
          dealerCode: a.dealerCode,
          weight: Number(a.weight) || 1,
          maxActiveLoad: Number(a.maxActiveLoad) || 25,
          isAvailable: Boolean(a.isAvailable),
        })),
      })
      flash(true, `Đã cập nhật trọng số Round-Robin cho chính sách ${editing.code}!`)
      setEditing(null)
      onReload()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusyId(null)
    }
  }

  return (
    <div>
      <div className="toolbar">
        <span style={{ fontWeight: 700 }}>Cấu hình Trọng số &amp; Năng lực Cố vấn (Smooth Weighted Round-Robin)</span>
        <span className="sp" />
        <div style={{ width: 220 }}>
          <PickerField label="" type="activeMember" value={testMemberNo} onChange={setTestMemberNo} placeholder="Chọn HV test phân công..." />
        </div>
      </div>

      <div style={{ display: 'grid', gap: 14 }}>
        {policies.map(p => (
          <div key={p.id} className="card" style={{ marginBottom: 0, borderColor: '#cbd5e1' }}>
            <div className="card-header" style={{ marginBottom: 10, paddingBottom: 8 }}>
              <div>
                <div style={{ fontWeight: 700, fontSize: 15 }}>
                  <span className="mono" style={{ color: '#00703c', marginRight: 8 }}>{p.code}</span>
                  {p.name}
                </div>
                <div className="muted" style={{ fontSize: 12 }}>{p.description}</div>
              </div>
              <div className="row" style={{ gap: 6 }}>
                <button type="button" className="btn ghost xs" onClick={() => setEditing(JSON.parse(JSON.stringify(p)))}>Sửa trọng số</button>
                <button type="button" id={`btn-rr-next-${p.id}`} className="btn xs" disabled={busyId === p.id} onClick={() => triggerNext(p.id)}>
                  {busyId === p.id ? 'Đang xoay...' : 'Phân công lượt kế tiếp'}
                </button>
              </div>
            </div>

            <div className="table-wrap">
              <table data-no-row-detail="true">
                <thead>
                  <tr>
                    <th>Cố vấn / CSKH</th>
                    <th>Phòng ban / Đại lý</th>
                    <th>Hạng chuyên trách</th>
                    <th className="right">Trọng số (Weight)</th>
                    <th className="right">Đã nhận / Tối đa</th>
                    <th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {(p.advisors || []).map(a => (
                    <tr key={a.id}>
                      <td>
                        <div><b>{a.displayName}</b></div>
                        <div className="muted mono" style={{ fontSize: 11 }}>{a.userCode}</div>
                      </td>
                      <td>{a.department} · <span className="mono">{a.dealerCode}</span></td>
                      <td><span className="badge info">{a.tierSpecialty}</span></td>
                      <td className="right tnum"><b>{a.weight}</b></td>
                      <td className="right tnum"><b>{a.currentCount}</b> / {a.maxActiveLoad}</td>
                      <td><span className={`badge ${a.isAvailable ? 'success' : 'dark'}`}>{a.isAvailable ? 'Sẵn sàng' : 'Tạm nghỉ'}</span></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        ))}
      </div>

      {editing && (
        <Modal
          title={`Điều chỉnh trọng số: ${editing.name}`}
          size="wide"
          onClose={() => setEditing(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setEditing(null)}>Hủy</button>
              <button type="button" className="btn" onClick={saveWeights}>Lưu cấu hình trọng số</button>
            </>
          }
        >
          <div className="table-wrap">
            <table data-no-row-detail="true">
              <thead>
                <tr>
                  <th>Cố vấn</th>
                  <th style={{ width: 110 }}>Trọng số</th>
                  <th style={{ width: 120 }}>Tải tối đa</th>
                  <th style={{ width: 110 }}>Sẵn sàng</th>
                </tr>
              </thead>
              <tbody>
                {(editing.advisors || []).map((a, idx) => (
                  <tr key={a.userCode}>
                    <td><b>{a.displayName}</b><div className="muted mono" style={{ fontSize: 11 }}>{a.userCode}</div></td>
                    <td>
                      <input
                        type="number"
                        min="1"
                        max="50"
                        value={a.weight}
                        onChange={e => setEditing(prev => ({
                          ...prev,
                          advisors: prev.advisors.map((x, i) => i === idx ? { ...x, weight: e.target.value } : x),
                        }))}
                      />
                    </td>
                    <td>
                      <input
                        type="number"
                        min="1"
                        max="500"
                        value={a.maxActiveLoad}
                        onChange={e => setEditing(prev => ({
                          ...prev,
                          advisors: prev.advisors.map((x, i) => i === idx ? { ...x, maxActiveLoad: e.target.value } : x),
                        }))}
                      />
                    </td>
                    <td>
                      <input
                        type="checkbox"
                        checked={a.isAvailable}
                        onChange={e => setEditing(prev => ({
                          ...prev,
                          advisors: prev.advisors.map((x, i) => i === idx ? { ...x, isAvailable: e.target.checked } : x),
                        }))}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Modal>
      )}
    </div>
  )
}

function AssignmentQueuePage({ queue, loading }) {
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [statusFilter, setStatusFilter] = useState('')

  const filtered = useMemo(() => {
    if (!statusFilter) return queue
    return queue.filter(x => String(x.status || '').toUpperCase() === statusFilter)
  }, [queue, statusFilter])

  const slice = useMemo(() => filtered.slice((page - 1) * pageSize, page * pageSize), [filtered, page, pageSize])

  return (
    <div>
      <div className="toolbar">
        <span style={{ fontWeight: 700 }}>Hàng đợi phân công CSKH ({fmtNum(filtered.length)})</span>
        <span className="sp" />
        <select style={{ width: 180 }} value={statusFilter} onChange={e => { setStatusFilter(e.target.value); setPage(1) }}>
          <option value="">Tất cả trạng thái</option>
          <option value="ASSIGNED">Đã phân công</option>
          <option value="IN_PROGRESS">Đang chăm sóc</option>
          <option value="COMPLETED">Hoàn tất</option>
        </select>
      </div>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead>
            <tr>
              <th>Mã phiếu</th>
              <th>Hội viên</th>
              <th>Hạng</th>
              <th>Phân loại &amp; Ưu tiên</th>
              <th>Cố vấn phụ trách</th>
              <th>Lý do định tuyến</th>
              <th>Trạng thái</th>
              <th>Thời gian</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={8} rows={4} />}
            {!loading && slice.length === 0 && <tr><td colSpan={8} className="center muted">Chưa có lượt phân công nào.</td></tr>}
            {!loading && slice.map(q => (
              <tr key={q.id}>
                <td className="mono"><b>{q.ticketCode}</b></td>
                <td>
                  <div><b>{q.memberName}</b></div>
                  <div className="muted mono" style={{ fontSize: 11 }}>{q.memberNo || '—'} · {q.phoneNo || '—'}</div>
                </td>
                <td><RankBadge rank={q.cardTypeUse} /></td>
                <td>
                  <div><span className="badge info">{q.qualificationTier}</span></div>
                  <div style={{ marginTop: 3 }}><StatusPill value={q.priority} /></div>
                </td>
                <td>
                  <div><b>{q.advisorName}</b></div>
                  <div className="muted mono" style={{ fontSize: 11 }}>{q.advisorUserCode}</div>
                </td>
                <td style={{ maxWidth: 240 }}>{q.reason || '—'}</td>
                <td><StatusPill value={q.status} /></td>
                <td className="mono" style={{ fontSize: 11.5 }}>{fmtDateTime(q.createdAtUtc)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={filtered.length} onPage={setPage} onPageSize={(ps) => { setPageSize(ps); setPage(1) }} />
    </div>
  )
}

function NoShowWorkflow({ reeng, loading, flash, onReload }) {
  const [kindFilter, setKindFilter] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [showBooking, setShowBooking] = useState(false)
  const [bookingReq, setBookingReq] = useState({ MemberNo: 'HV000002', DealerCode: 'DL001', ReferenceCode: '', Notes: 'Lịch hẹn bảo dưỡng 3S' })
  const [busyId, setBusyId] = useState(null)
  const [scanning, setScanning] = useState(false)

  const items = useMemo(() => {
    const list = reeng?.items || []
    if (!kindFilter) return list
    return list.filter(x => x.kind === kindFilter)
  }, [reeng, kindFilter])

  const slice = useMemo(() => items.slice((page - 1) * pageSize, page * pageSize), [items, page, pageSize])

  const scanAll = async () => {
    setScanning(true)
    try {
      const res = await api.reengagementScan()
      flash(true, res.message)
      onReload()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setScanning(false)
    }
  }

  const markNoShow = async (id) => {
    setBusyId(id)
    try {
      const res = await api.bookingMarkNoShow(id, { reason: 'Khách không đến theo lịch hẹn bảo dưỡng', bonusPointsOffered: 200 })
      flash(true, res.message)
      onReload()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusyId(null)
    }
  }

  const advanceStep = async (item, recover = false) => {
    setBusyId(item.id)
    try {
      await api.reengagementAdvance(item.id, {
        targetStatus: recover ? 'RECOVERED' : undefined,
        awardBonusPoints: recover,
        notes: recover ? `Đã phục hồi thành công & cộng ${item.bonusPointsOffered || 0} điểm tri ân.` : undefined,
      })
      flash(true, recover ? `Đã xác nhận phục hồi thành công cho ${item.memberName}!` : `Đã chuyển chuỗi phục hồi ${item.code} sang bước kế tiếp!`)
      onReload()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusyId(null)
    }
  }

  const createBooking = async (e) => {
    e.preventDefault()
    try {
      await api.bookingCreate(bookingReq)
      flash(true, 'Đã tạo lịch hẹn dịch vụ mới!')
      setShowBooking(false)
      onReload()
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  return (
    <div>
      <div className="toolbar">
        <div className="row" style={{ gap: 8 }}>
          <select style={{ width: 210 }} value={kindFilter} onChange={e => { setKindFilter(e.target.value); setPage(1) }}>
            <option value="">Tất cả loại ({(reeng?.items || []).length})</option>
            <option value="BOOKING_NOSHOW">Lịch hẹn &amp; No-Show</option>
            <option value="EXPIRED_VOUCHER">Voucher hết hạn / sắp hết hạn</option>
            <option value="IDLE_MEMBER">Hội viên ít tương tác</option>
          </select>
        </div>
        <span className="sp" />
        <button type="button" id="btn-scan-reengagement" className="btn ghost sm" disabled={scanning} onClick={scanAll}>
          {scanning ? 'Đang quét...' : 'Quét Voucher hết hạn & HV ngủ đông'}
        </button>
        <button type="button" id="btn-create-booking" className="btn sm" onClick={() => setShowBooking(true)}>+ Tạo lịch hẹn 3S</button>
      </div>

      <div className="table-wrap">
        <table data-no-row-detail="true">
          <thead>
            <tr>
              <th>Mã / Chứng từ</th>
              <th>Loại chuỗi</th>
              <th>Hội viên</th>
              <th>Bước &amp; Kênh</th>
              <th className="right">Điểm ưu đãi</th>
              <th>Cố vấn phụ trách</th>
              <th>Trạng thái</th>
              <th>Thao tác phục hồi</th>
            </tr>
          </thead>
          <tbody>
            {loading && <SkeletonRows cols={8} rows={4} />}
            {!loading && slice.length === 0 && <tr><td colSpan={8} className="center muted">Không có dữ liệu phục hồi / tái tương tác.</td></tr>}
            {!loading && slice.map(item => (
              <tr key={item.id}>
                <td>
                  <div className="mono"><b>{item.code}</b></div>
                  <div className="muted mono" style={{ fontSize: 11 }}>{item.referenceCode || '—'}</div>
                </td>
                <td><KindBadge kind={item.kind} /></td>
                <td>
                  <div><b>{item.memberName}</b> <RankBadge rank={item.cardTypeUse} /></div>
                  <div className="muted mono" style={{ fontSize: 11 }}>{item.memberNo} · {item.phoneNo || '—'}</div>
                </td>
                <td>
                  <div>Bước <b>{item.recoveryStep}</b>/3 · <span className="mono">{item.recoveryChannel}</span></div>
                  <div className="muted" style={{ fontSize: 11, maxWidth: 220 }}>{item.notes}</div>
                </td>
                <td className="right tnum"><b>{fmtNum(item.bonusPointsOffered)}</b> đ</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{item.assignedAdvisor || 'Chưa gán'}</td>
                <td><StatusPill value={item.status} /></td>
                <td>
                  <div className="row" style={{ gap: 4, flexWrap: 'wrap' }}>
                    {item.status === 'SCHEDULED' && (
                      <button type="button" className="btn danger xs" disabled={busyId === item.id} onClick={() => markNoShow(item.id)}>
                        Đánh dấu No-Show
                      </button>
                    )}
                    {(item.status === 'NOSHOW' || item.status === 'RECOVERY_QUEUED' || item.status === 'REENGAGED') && (
                      <>
                        <button type="button" className="btn info xs" disabled={busyId === item.id} onClick={() => advanceStep(item, false)}>
                          Gửi bước tiếp
                        </button>
                        <button type="button" className="btn success xs" disabled={busyId === item.id} onClick={() => advanceStep(item, true)}>
                          Đã phục hồi
                        </button>
                      </>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={pageSize} total={items.length} onPage={setPage} onPageSize={(ps) => { setPageSize(ps); setPage(1) }} />

      {showBooking && (
        <Modal
          title="Tạo Lịch hẹn Dịch vụ 3S (Theo dõi No-Show)"
          onClose={() => setShowBooking(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setShowBooking(false)}>Đóng</button>
              <button type="submit" form="bk-create-form" className="btn">Lưu lịch hẹn</button>
            </>
          }
        >
          <form id="bk-create-form" onSubmit={createBooking}>
            <div className="form-grid">
              <PickerField label="Hội viên *" type="activeMember" required value={bookingReq.MemberNo} onChange={v => setBookingReq({ ...bookingReq, MemberNo: v })} />
              <PickerField label="Đại lý" type="dealer" value={bookingReq.DealerCode} onChange={v => setBookingReq({ ...bookingReq, DealerCode: v })} />
              <div><label>Mã lịch hẹn</label><input value={bookingReq.ReferenceCode} onChange={e => setBookingReq({ ...bookingReq, ReferenceCode: e.target.value })} placeholder="APPT-2026-009" /></div>
              <div><label>Ghi chú</label><input value={bookingReq.Notes} onChange={e => setBookingReq({ ...bookingReq, Notes: e.target.value })} /></div>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
