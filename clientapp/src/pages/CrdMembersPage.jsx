/**
 * CrdMembersPage.jsx — Quản lý Đăng ký & Thông tin Hội viên Loyalty.
 * - Thanh lọc đa cột thu gọn được chuẩn điều hành.
 * - Mọi Mã hội viên & mỗi dòng bảng mở Ngăn kéo Chi tiết Hội viên 9 Tab.
 * - Quy trình 2 bước (Lưu nháp / Lưu và Duyệt) & phê duyệt 2 cấp Đại lý → HTV → Hoàn tất.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { validCode } from './member360-model.mjs'
import { api, downloadCsv, fmtNum } from '../api'
import { CollapsibleFilterBar, Icon, SkeletonRows, WorkflowStepper } from '../components/EnterprisePrimitives'
import MemberDetailDrawer from '../components/MemberDetailDrawer'
import { DuplicateScannerBanner, EnrichCompanyButton } from '../components/DuplicateMergePanel'
import { Flash, Modal, Pager, PickerField, RankBadge, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/components/VinaPageExportContext'
import { VinaSavedViewsBar } from '../vinacore-ui/index.js'

const MEMBER_STEPS = ['Khởi tạo', 'Đại lý duyệt', 'HTV duyệt', 'Kích hoạt thẻ']
function memberStepIndex(status) {
  const s = String(status || '').toUpperCase()
  if (s === 'FINISH' || s === 'APPROVE') return 4
  if (s === 'APPROVE2') return 2
  if (s === 'APPROVE1') return 1
  return 0
}

export default function CrdMembersPage() {
  const nav = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [onlyActive, setOnlyActive] = useState(false)
  const [onlyException, setOnlyException] = useState(false)
  const [filter, setFilter] = useState({
    MemberNo: '', MemberName: '', PhoneNo: '', CarNo: '', VIN: '',
    DLCodeRegis: '', RegisStatus: '', CardTypeUse: '', SourceRegisType: '', MinPointAvail: '',
    Ft_PageIndex: 0, Ft_PageSize: 15
  })
  const [segmentCounts, setSegmentCounts] = useState({})
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [detailRow, setDetailRow] = useState(null)
  const [editRow, setEditRow] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const activeFilterCount = useMemo(() => {
    let n = onlyException ? 1 : 0
    for (const [k, v] of Object.entries(filter)) {
      if (k === 'Ft_PageIndex' || k === 'Ft_PageSize') continue
      if (v !== '' && v !== null && v !== undefined) n++
    }
    return n
  }, [filter, onlyException])

  const load = async (f = filter, activeOnly = onlyActive) => {
    setLoading(true)
    try {
      const clean = {}
      for (const [k, v] of Object.entries(f)) {
        if (v !== '' && v !== null && v !== undefined) clean[k] = v
      }
      const r = activeOnly ? await api.crdMembersActive(clean) : await api.crdMembersSearch(clean)
      let items = r.items || []
      if (onlyException) {
        items = items.filter(x => x.flagExceptionally === '1')
      }
      setRows(items)
      setTotal(onlyException ? items.length : (r.total || items.length))
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter, onlyActive) }, [filter.Ft_PageIndex, filter.Ft_PageSize, onlyActive, onlyException])

  useEffect(() => {
    api.savedViewSegments('miniloyalty', 'crd-members')
      .then(res => {
        const map = {}
        for (const s of (res?.segments || [])) map[s.id] = s.count
        setSegmentCounts(map)
      })
      .catch(() => {})
  }, [total])

  const doAction = async (memberNo, action, label) => {
    try {
      const fn = {
        approveByDealer: api.crdMemberApproveByDealer,
        approve: api.crdMemberApprove,
        finish: api.crdMemberFinish,
        cancel: api.crdMemberCancel,
        delete: api.crdMemberDelete,
      }[action]
      await fn({ MemberNo: memberNo, Remark: `${label} từ hệ thống quản trị` })
      flash(true, `Đã ${label} hội viên ${memberNo}!`)
      load(filter, onlyActive)
    } catch (e) { flash(false, e.message) }
  }

  const resetFilters = () => {
    const empty = {
      MemberNo: '', MemberName: '', PhoneNo: '', CarNo: '', VIN: '',
      DLCodeRegis: '', RegisStatus: '', CardTypeUse: '', SourceRegisType: '', MinPointAvail: '',
      Ft_PageIndex: 0, Ft_PageSize: 15
    }
    setFilter(empty)
    setOnlyActive(false)
    setOnlyException(false)
    load(empty, false)
  }

  useVinaPageExport({
    label: 'Danh sách Hội viên Loyalty',
    onExcel: () => api.exportTableXlsx({
      title: 'DANH SÁCH HỘI VIÊN VINACORE MEMBERSHIP LOYALTY',
      sheetName: 'HoiVienLoyalty',
      fileName: 'danh-sach-hoi-vien-loyalty.xlsx',
      columns: [
        { header: 'Mã hội viên', key: 'memberNo', width: 16 },
        { header: 'Mã kỳ thẻ', key: 'cc_CardNo', width: 16 },
        { header: 'Tên hội viên', key: 'memberName', width: 26 },
        { header: 'SĐT', key: 'phoneNo', width: 14 },
        { header: 'Biển số xe', key: 'carNo', width: 14 },
        { header: 'Số khung (VIN)', key: 'vin', width: 20 },
        { header: 'Đại lý ĐK', key: 'dlCodeRegis', width: 12 },
        { header: 'Hạng SD', key: 'cardTypeUse', width: 10 },
        { header: 'Điểm khả dụng', key: 'pointAvail', width: 14, align: 'right' },
        { header: 'Trạng thái ĐK', key: 'regisStatus', width: 14 }
      ],
      rows
    }),
    onPdf: () => api.exportTablePdf({
      title: 'DANH SÁCH HỘI VIÊN VINACORE MEMBERSHIP LOYALTY',
      subtitle: `${rows.length} hội viên hiển thị (Tổng ${total})`,
      fileName: 'danh-sach-hoi-vien-loyalty.pdf',
      columns: [
        { header: 'Mã HV', key: 'memberNo', width: 14 },
        { header: 'Tên hội viên', key: 'memberName', width: 24 },
        { header: 'SĐT', key: 'phoneNo', width: 13 },
        { header: 'Biển số', key: 'carNo', width: 12 },
        { header: 'Hạng', key: 'cardTypeUse', width: 8 },
        { header: 'Điểm KD', key: 'pointAvail', width: 12, align: 'right' },
        { header: 'Trạng thái', key: 'regisStatus', width: 12 }
      ],
      rows,
      orientation: 'landscape'
    })
  }, [rows, total])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h1 className="card-title">Quản lý Thông tin &amp; Đăng ký Hội viên</h1>
            <div className="muted">Tra cứu hồ sơ 3S, luồng phê duyệt 2 cấp (Đại lý → HTV → Hoàn tất) và xem chi tiết 9 phân mục hội viên</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => downloadCsv('/api/crd-member/export', filter)}>Xuất CSV</button>
            <button type="button" id="btn-open-member-create" className="btn sm" onClick={() => setShowCreate(true)}>+ Đăng ký Hội viên</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <DuplicateScannerBanner onMerged={() => load(filter, onlyActive)} />

        <VinaSavedViewsBar
          appCode="miniloyalty"
          screenKey="crd-members"
          apiBaseUrl="/api/v1/saved-views"
          currentFilters={{
            MemberNo: filter.MemberNo,
            MemberName: filter.MemberName,
            PhoneNo: filter.PhoneNo,
            CardTypeUse: filter.CardTypeUse,
            RegisStatus: filter.RegisStatus,
            SourceRegisType: filter.SourceRegisType,
            MinPointAvail: filter.MinPointAvail,
            onlyActive,
            onlyException,
          }}
          defaultViews={[
            { id: 'seg-vip-gp', name: 'VIP Vàng / Bạch kim', isPinned: true, count: segmentCounts['seg-vip-gp'], filters: { CardTypeUse: 'G,P' } },
            { id: 'seg-pending-2step', name: 'Chờ duyệt cấp Đại lý/HTV', isPinned: true, count: segmentCounts['seg-pending-2step'], filters: { RegisStatus: 'PENDING' } },
            { id: 'seg-high-points', name: 'Điểm khả dụng >= 1.500', isPinned: true, count: segmentCounts['seg-high-points'], filters: { MinPointAvail: 1500 } },
            { id: 'seg-online', name: 'Đăng ký Trực tuyến', isPinned: false, count: segmentCounts['seg-online'], filters: { SourceRegisType: 'ON' } },
            { id: 'seg-exception', name: 'Hội viên Đặc cách', isPinned: false, count: segmentCounts['seg-exception'], filters: { onlyException: true } },
          ]}
          onApplyView={(f) => {
            const next = {
              MemberNo: f.MemberNo || '',
              MemberName: f.MemberName || '',
              PhoneNo: f.PhoneNo || '',
              CarNo: f.CarNo || '',
              VIN: f.VIN || '',
              DLCodeRegis: f.DLCodeRegis || '',
              RegisStatus: f.RegisStatus || '',
              CardTypeUse: f.CardTypeUse || '',
              SourceRegisType: f.SourceRegisType || '',
              MinPointAvail: f.MinPointAvail ?? '',
              Ft_PageIndex: 0,
              Ft_PageSize: filter.Ft_PageSize,
            }
            const act = Boolean(f.onlyActive)
            setFilter(next)
            setOnlyActive(act)
            setOnlyException(Boolean(f.onlyException))
            load(next, act)
          }}
          onResetFilters={resetFilters}
        />

        <CollapsibleFilterBar
          title="Điều kiện tra cứu hội viên"
          activeCount={activeFilterCount}
          searchLabel="Tìm kiếm"
          onSearch={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); setOnlyActive(false); load(nf, false) }}
          onReset={resetFilters}
          headerActions={
            <button
              type="button"
              className={`btn xs ${onlyActive ? 'info' : 'ghost'}`}
              onClick={() => { const nf = { ...filter, Ft_PageIndex: 0 }; setFilter(nf); setOnlyActive(a => !a) }}
            >
              {onlyActive ? 'Đang lọc: Hội viên hiệu lực' : 'Chỉ hội viên hiệu lực'}
            </button>
          }
          extraRail={
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, fontSize: 12, cursor: 'pointer' }}>
              <input type="checkbox" checked={onlyException} onChange={e => setOnlyException(e.target.checked)} />
              <span>Hội viên đặc cách</span>
            </label>
          }
        >
          <div><label>Mã hội viên</label><input value={filter.MemberNo} onChange={e => setFilter({ ...filter, MemberNo: e.target.value })} placeholder="HV000001" /></div>
          <div><label>Tên hội viên</label><input value={filter.MemberName} onChange={e => setFilter({ ...filter, MemberName: e.target.value })} placeholder="Nguyễn..." /></div>
          <div><label>Số điện thoại</label><input value={filter.PhoneNo} onChange={e => setFilter({ ...filter, PhoneNo: e.target.value })} placeholder="090..." /></div>
          <div><label>Biển số xe</label><input value={filter.CarNo} onChange={e => setFilter({ ...filter, CarNo: e.target.value })} placeholder="30A-..." /></div>
          <div><label>Số khung (VIN)</label><input value={filter.VIN} onChange={e => setFilter({ ...filter, VIN: e.target.value })} placeholder="17 ký tự" /></div>
          <PickerField label="Đại lý phát hành" type="dealer" value={filter.DLCodeRegis} onChange={v => setFilter({ ...filter, DLCodeRegis: v })} />
          <div>
            <label>Hạng sử dụng</label>
            <select value={filter.CardTypeUse} onChange={e => setFilter({ ...filter, CardTypeUse: e.target.value })}>
              <option value="">Tất cả hạng</option>
              <option value="I">I — Tiêu chuẩn</option>
              <option value="N">N — Xe mới</option>
              <option value="S">S — Bạc</option>
              <option value="G">G — Vàng</option>
              <option value="P">P — Bạch kim</option>
              <option value="G,P">G,P — VIP (Vàng &amp; Bạch kim)</option>
            </select>
          </div>
          <div><label>Điểm khả dụng tối thiểu</label><input type="number" min="0" value={filter.MinPointAvail} onChange={e => setFilter({ ...filter, MinPointAvail: e.target.value })} placeholder="VD: 1500" /></div>
          <div>
            <label>Trạng thái đăng ký</label>
            <select value={filter.RegisStatus} onChange={e => setFilter({ ...filter, RegisStatus: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="PENDING">Chờ duyệt</option>
              <option value="APPROVE1">Đại lý đã duyệt</option>
              <option value="APPROVE2">HTV đã duyệt</option>
              <option value="FINISH">Hoàn tất</option>
              <option value="CANCEL">Đã hủy</option>
            </select>
          </div>
          <div>
            <label>Nguồn mở thẻ</label>
            <select value={filter.SourceRegisType} onChange={e => setFilter({ ...filter, SourceRegisType: e.target.value })}>
              <option value="">Tất cả</option>
              <option value="OFF">Tại đại lý (Offline)</option>
              <option value="ON">Trực tuyến (Online)</option>
            </select>
          </div>
        </CollapsibleFilterBar>

        <div className="toolbar">
          <span style={{ fontWeight: 700, fontSize: 13.5 }}>Danh sách hội viên ({fmtNum(total)} hội viên)</span>
          <span className="muted">Nhấn vào Mã hội viên hoặc dòng bất kỳ để mở Hồ sơ Hội viên 360 toàn trang</span>
        </div>

        <div className="table-wrap">
          <table data-no-row-detail="true">
            <thead>
              <tr>
                <th>Mã hội viên / Kỳ thẻ</th>
                <th>Khách hàng &amp; SĐT</th>
                <th>Xe (Biển số / Số khung)</th>
                <th>Đại lý phát hành</th>
                <th>Hạng SD / Thực</th>
                <th className="right">Điểm khả dụng</th>
                <th>Trạng thái</th>
                <th>Thao tác luồng</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={8} rows={5} />}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Không có hội viên phù hợp.</td></tr>}
              {!loading && rows.map(m => (
                <tr key={m.memberNo} className="clickable" data-no-row-detail="true" data-member-no={m.memberNo} onClick={() => nav(`/members/${encodeURIComponent(m.memberNo)}`)}>
                  <td>
                    <button
                      type="button"
                      className="code-link"
                      data-testid={`member-code-${m.memberNo}`}
                      onClick={e => { e.stopPropagation(); nav(`/members/${encodeURIComponent(m.memberNo)}`) }}
                    >
                      {m.memberNo}
                    </button>
                    {validCode(m.memberNo) && <span><button type="button" className="code-link" style={{ minHeight: 44, fontSize: 12, marginInlineStart: 8 }} data-testid="member-summary-link" onClick={e => { e.stopPropagation(); nav('/members/'+encodeURIComponent(m.memberNo)+'/summary') }}>Xem tóm tắt</button></span>}
                    <div className="muted mono" style={{ fontSize: 11.5 }}>{m.cc_CardNo || 'Chưa cấp thẻ'}</div>
                  </td>
                  <td>
                    <div><b>{m.memberName}</b></div>
                    <div className="muted" style={{ fontSize: 11.5 }}>{m.phoneNo} · {m.idCardNo || '—'}</div>
                  </td>
                  <td>
                    <div className="mono">{m.carNo}</div>
                    <div className="muted mono" style={{ fontSize: 11 }}>{m.vin} · {m.modelCode}</div>
                  </td>
                  <td>
                    <div className="mono">{m.dlCodeRegis}</div>
                    <div className="muted" style={{ fontSize: 11 }}>{m.mdcp_DLCPName || ''}</div>
                  </td>
                  <td>
                    <div className="row" style={{ gap: 4 }}>
                      <RankBadge rank={m.cardTypeUse} />
                      {m.cardTypeInit && m.cardTypeInit !== m.cardTypeUse && (
                        <span className="muted" style={{ fontSize: 11 }}>Thực: {m.cardTypeInit}</span>
                      )}
                    </div>
                  </td>
                  <td className="right tnum"><b>{fmtNum(m.pointAvail)}</b></td>
                  <td>
                    <div><StatusBadge value={m.regisStatus} /></div>
                    <div style={{ marginTop: 3 }}><StatusBadge value={m.memberStatus} /></div>
                  </td>
                  <td onClick={e => e.stopPropagation()}>
                    <div className="row" style={{ flexWrap: 'wrap', gap: 4 }}>
                      <button type="button" className="btn ghost xs" onClick={() => setEditRow(m)}>Sửa</button>
                      <EnrichCompanyButton customerId={m.memberNo} onEnriched={() => load(filter, onlyActive)} />
                      {m.regisStatus === 'PENDING' && (
                        <>
                          <button type="button" className="btn info xs" onClick={() => doAction(m.memberNo, 'approveByDealer', 'Duyệt ĐL')}>Duyệt ĐL</button>
                          <button type="button" className="btn danger xs" onClick={() => doAction(m.memberNo, 'delete', 'Xóa')}>Xóa</button>
                        </>
                      )}
                      {m.regisStatus === 'APPROVE1' && (
                        <button type="button" className="btn warning xs" onClick={() => doAction(m.memberNo, 'approve', 'Duyệt HTV')}>Duyệt HTV</button>
                      )}
                      {m.regisStatus === 'APPROVE2' && (
                        <button type="button" className="btn success xs" onClick={() => doAction(m.memberNo, 'finish', 'Hoàn tất')}>Hoàn tất</button>
                      )}
                      {m.regisStatus !== 'CANCEL' && m.regisStatus !== 'PENDING' && (
                        <button type="button" className="btn gray xs" onClick={() => doAction(m.memberNo, 'cancel', 'Hủy')}>Hủy</button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager
          page={filter.Ft_PageIndex + 1}
          pageSize={filter.Ft_PageSize}
          total={total}
          onPage={p => setFilter({ ...filter, Ft_PageIndex: p - 1 })}
        />
      </div>

      {showCreate && (
        <MemberCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(m, approved) => {
            setShowCreate(false)
            flash(true, `Đã ${approved ? 'Lưu và Duyệt' : 'Lưu nháp'} hội viên ${m?.memberNo || ''} thành công!`)
            load(filter, onlyActive)
          }}
        />
      )}

      {editRow && (
        <MemberEditModal
          member={editRow}
          onClose={() => setEditRow(null)}
          onSaved={() => {
            setEditRow(null)
            flash(true, `Đã cập nhật hội viên ${editRow.memberNo}!`)
            load(filter, onlyActive)
          }}
        />
      )}

      {detailRow && (
        <MemberDetailDrawer
          member={detailRow}
          onClose={() => setDetailRow(null)}
          onChanged={() => load(filter, onlyActive)}
        />
      )}
    </div>
  )
}

function MemberCreateModal({ onClose, onSaved }) {
  const [f, setF] = useState({
    MemberName: '', PhoneNo: '', IDCardNo: '', MemberGender: 'M', DateOfBirth: '1990-01-01',
    CarNo: '', VIN: '', ModelCode: 'SU2ID-CKD', ModelName: 'VinaCore CUV', TradeMarkCode: 'VINACORE',
    DLCodeRegis: 'DL001', OrgID: '3253935001', CardTypeUse: 'I', CardTypeInit: 'I',
    PurchaseType: 'BUYNEW', SourceRegisType: 'OFF',
    PointBuyCar: 0, PointIntro: 0, MemberNoIntro: '', PointBuyCreta: 0, PointVoucherNewCar: 0,
    MemAddress: 'Hà Nội', ProvinceCode: '01', DistrictCode: '001',
    WarrantyExpiryDate: '2031-08-01', MemberFilePath: '', Remark: ''
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const up = (k, v) => setF(p => ({ ...p, [k]: v }))

  const calcCreta = async () => {
    setErr('')
    try {
      const r = await api.crdMemberCalcCreta({
        CardTypeUse: f.CardTypeUse, ModelCode: f.ModelCode, VIN: f.VIN, CarNo: f.CarNo, PhoneNo: f.PhoneNo
      })
      const calc = r.data?.crd_MemberRegisCalcPoint
      if (calc) up('PointBuyCreta', calc.pointBuyCreta ?? 0)
    } catch (e) { setErr(e.message) }
  }

  const submit = async (approve) => {
    setErr('')
    if (!f.MemberName.trim() || !f.PhoneNo.trim() || !f.CarNo.trim() || f.VIN.trim().length !== 17) {
      return setErr('Cần nhập đủ Tên hội viên, SĐT, Biển số xe và Số khung VIN (đủ 17 ký tự).')
    }
    setSaving(true)
    try {
      const payload = {
        ...f,
        PointBuyCar: Number(f.PointBuyCar) || 0,
        PointIntro: Number(f.PointIntro) || 0,
        PointBuyCreta: Number(f.PointBuyCreta) || 0,
        PointVoucherNewCar: Number(f.PointVoucherNewCar) || 0,
      }
      const res = approve ? await api.crdMemberSaveAndApprove(payload) : await api.crdMemberSave(payload)
      onSaved(res.data?.crd_Member, approve)
    } catch (e) { setErr(e.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo mới Đăng ký Hội viên Loyalty"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="button" id="btn-member-save-draft" className="btn ghost" disabled={saving} onClick={() => submit(false)}>Lưu</button>
          <button type="button" id="btn-member-save-approve" className="btn" disabled={saving} onClick={() => submit(true)}>
            {saving ? 'Đang lưu...' : 'Lưu và Duyệt'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
      <WorkflowStepper steps={MEMBER_STEPS} currentIdx={0} />
      <div className="form-grid">
        <div><label>Họ và tên *</label><input id="cm-name" value={f.MemberName} onChange={e => up('MemberName', e.target.value)} placeholder="Nguyễn Văn A" /></div>
        <div><label>Số điện thoại *</label><input id="cm-phone" value={f.PhoneNo} onChange={e => up('PhoneNo', e.target.value)} placeholder="0901234567" /></div>
        <div><label>CMT / CCCD</label><input id="cm-idcard" value={f.IDCardNo} onChange={e => up('IDCardNo', e.target.value)} placeholder="001090123456" /></div>
        <div>
          <label>Giới tính</label>
          <select value={f.MemberGender} onChange={e => up('MemberGender', e.target.value)}>
            <option value="M">Nam</option>
            <option value="F">Nữ</option>
          </select>
        </div>
        <div><label>Ngày sinh</label><input type="date" value={f.DateOfBirth} onChange={e => up('DateOfBirth', e.target.value)} /></div>
        <div><label>Biển số xe *</label><input id="cm-carno" value={f.CarNo} onChange={e => up('CarNo', e.target.value)} placeholder="30H-888.99" /></div>
        <div><label>Số khung VIN (17 ký tự) *</label><input id="cm-vin" value={f.VIN} onChange={e => up('VIN', e.target.value)} placeholder="RLHJF202600000888" maxLength={17} /></div>
        <PickerField
          label="Mã dòng xe"
          type="carModel"
          value={f.ModelCode}
          onChange={v => up('ModelCode', v)}
          onPickRow={row => up('ModelName', getPropCI(row, 'modelName') || f.ModelName)}
        />
        <div><label>Tên Model</label><input value={f.ModelName} onChange={e => up('ModelName', e.target.value)} /></div>
        <PickerField
          label="Đại lý đăng ký"
          type="dealer"
          value={f.DLCodeRegis}
          onChange={v => up('DLCodeRegis', v)}
          onPickRow={row => up('OrgID', getPropCI(row, 'orgID') || f.OrgID)}
        />
        <div><label>Mã đơn vị</label><input value={f.OrgID} onChange={e => up('OrgID', e.target.value)} /></div>
        <div>
          <label>Hạng sử dụng</label>
          <select value={f.CardTypeUse} onChange={e => up('CardTypeUse', e.target.value)}>
            <option value="I">I — Tiêu chuẩn</option><option value="N">N — Xe mới</option>
            <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
          </select>
        </div>
        <div>
          <label>Hạng thực</label>
          <select value={f.CardTypeInit} onChange={e => up('CardTypeInit', e.target.value)}>
            <option value="I">I — Tiêu chuẩn</option><option value="N">N — Xe mới</option>
            <option value="S">S — Bạc</option><option value="G">G — Vàng</option><option value="P">P — Bạch kim</option>
          </select>
        </div>
        <div>
          <label>Hình thức mua xe</label>
          <select value={f.PurchaseType} onChange={e => up('PurchaseType', e.target.value)}>
            <option value="BUYNEW">Mua xe mới</option><option value="BUYADD">Mua thêm xe</option>
            <option value="BUYUSED">Xe đã qua sử dụng</option><option value="EXCHANGE">Đổi xe</option>
          </select>
        </div>
        <div>
          <label>Nguồn mở thẻ</label>
          <select value={f.SourceRegisType} onChange={e => up('SourceRegisType', e.target.value)}>
            <option value="OFF">Tại đại lý (Offline)</option><option value="ON">Trực tuyến (Online)</option>
          </select>
        </div>
        <div><label>Điểm mua xe</label><input type="number" value={f.PointBuyCar} onChange={e => up('PointBuyCar', e.target.value)} /></div>
        <div><label>Điểm giới thiệu</label><input type="number" value={f.PointIntro} onChange={e => up('PointIntro', e.target.value)} /></div>
        <PickerField label="HV giới thiệu" type="activeMember" value={f.MemberNoIntro} onChange={v => up('MemberNoIntro', v)} />
        <div>
          <label>Điểm KM xe mới</label>
          <div className="picker-box">
            <input type="number" value={f.PointBuyCreta} onChange={e => up('PointBuyCreta', e.target.value)} />
            <button type="button" className="btn gray sm" onClick={calcCreta}>Tính</button>
          </div>
        </div>
        <div><label>Điểm Voucher xe mới</label><input type="number" value={f.PointVoucherNewCar} onChange={e => up('PointVoucherNewCar', e.target.value)} /></div>
        <PickerField label="Tỉnh/TP" type="province" value={f.ProvinceCode} onChange={v => up('ProvinceCode', v)} />
        <PickerField label="Quận/Huyện" type="district" value={f.DistrictCode} onChange={v => up('DistrictCode', v)} />
        <div><label>Địa chỉ</label><input value={f.MemAddress} onChange={e => up('MemAddress', e.target.value)} /></div>
        <div><label>File đính kèm (bắt buộc nếu đặc cách)</label><input value={f.MemberFilePath} onChange={e => up('MemberFilePath', e.target.value)} placeholder="/uploads/hoso.pdf" /></div>
        <div><label>Ghi chú</label><input value={f.Remark} onChange={e => up('Remark', e.target.value)} /></div>
      </div>
    </Modal>
  )
}

function MemberEditModal({ member, onClose, onSaved }) {
  const [f, setF] = useState({
    MemberNo: member.memberNo,
    MemberName: member.memberName || '',
    PhoneNo: member.phoneNo || '',
    IDCardNo: member.idCardNo || '',
    MemAddress: member.memAddress || '',
    CarNo: member.carNo || '',
    ModelName: member.modelName || '',
    Remark: member.remark || '',
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      if (member.regisStatus === 'PENDING') await api.crdMemberUpdate(f)
      else await api.crdMemberUpdateInfor(f)
      onSaved()
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Cập nhật thông tin Hội viên ${member.memberNo}`}
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="cm-edit-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu cập nhật'}</button>
        </>
      }
    >
      <form id="cm-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} />}
        <div className="form-grid">
          <div><label>Tên hội viên</label><input value={f.MemberName} onChange={e => setF({ ...f, MemberName: e.target.value })} /></div>
          <div><label>Số điện thoại</label><input value={f.PhoneNo} onChange={e => setF({ ...f, PhoneNo: e.target.value })} /></div>
          <div><label>CMT/CCCD</label><input value={f.IDCardNo} onChange={e => setF({ ...f, IDCardNo: e.target.value })} /></div>
          <div><label>Biển số xe</label><input value={f.CarNo} onChange={e => setF({ ...f, CarNo: e.target.value })} /></div>
          <div><label>Dòng xe</label><input value={f.ModelName} onChange={e => setF({ ...f, ModelName: e.target.value })} /></div>
          <div><label>Địa chỉ</label><input value={f.MemAddress} onChange={e => setF({ ...f, MemAddress: e.target.value })} /></div>
        </div>
        <div><label>Ghi chú</label><input value={f.Remark} onChange={e => setF({ ...f, Remark: e.target.value })} /></div>
      </form>
    </Modal>
  )
}
