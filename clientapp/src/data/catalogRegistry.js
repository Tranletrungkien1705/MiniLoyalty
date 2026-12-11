// Clean Loyalty/DMS Master Registry
export const CATALOG_REGISTRY = [
  {
    "id": "crd-card",
    "group": "2. Hội viên & Thẻ (Crd/Req)",
    "code": "CrdCard",
    "title": "Thẻ hội viên (Crd_Card)",
    "listPath": "/api/crd-card/search",
    "listMethod": "POST",
    "createPath": "/api/crd-card/create",
    "createMethod": "POST",
    "updatePath": "/api/crd-card/update",
    "updateMethod": "POST",
    "deletePath": "/api/crd-card/delete",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-card/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "CardNo",
    "filters": [
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "DLCodeRegis",
        "label": "DLCodeRegis",
        "type": "text"
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      },
      {
        "name": "CardSourceCode",
        "label": "CardSourceCode",
        "type": "text"
      },
      {
        "name": "VIN",
        "label": "VIN",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text",
        "required": true
      },
      {
        "name": "CardNoPrev",
        "label": "CardNoPrev",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "ObjectCode",
        "label": "ObjectCode",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CardSourceCode",
        "label": "CardSourceCode",
        "type": "text",
        "required": false
      },
      {
        "name": "RankPolicyCode",
        "label": "RankPolicyCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCodeExceptionally",
        "label": "DLCodeExceptionally",
        "type": "text",
        "required": false
      },
      {
        "name": "PointBonus",
        "label": "PointBonus",
        "type": "number",
        "required": false
      },
      {
        "name": "PointPurchaseAddCar",
        "label": "PointPurchaseAddCar",
        "type": "number",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date",
        "required": false
      },
      {
        "name": "PointTotal",
        "label": "PointTotal",
        "type": "number",
        "required": false
      },
      {
        "name": "PointBlock",
        "label": "PointBlock",
        "type": "number",
        "required": false
      },
      {
        "name": "PointAvail",
        "label": "PointAvail",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountTotal",
        "label": "AmountTotal",
        "type": "number",
        "required": false
      }
    ]
  },
  {
    "id": "crd-card-rank",
    "group": "2. Hội viên & Thẻ (Crd/Req)",
    "code": "CrdCardRank",
    "title": "Xét hạng & Lịch sử hạng thẻ (Crd_CardRank)",
    "listPath": "/api/crd-card-rank/search",
    "listMethod": "POST",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-card-rank/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "CardRankNo",
    "filters": [
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date"
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "CardTypeUse",
        "label": "CardTypeUse",
        "type": "text"
      },
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text"
      },
      {
        "name": "CarNo",
        "label": "CarNo",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "CardRankNo",
        "label": "Số phiếu xét hạng",
        "type": "text",
        "required": true
      },
      {
        "name": "CardNo",
        "label": "Số thẻ",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "CardSourceCode",
        "label": "Loại kỳ thẻ (NEW/UP/KEEP/DOWN)",
        "type": "text",
        "required": false
      },
      {
        "name": "CardTypeUse",
        "label": "Hạng sử dụng",
        "type": "text",
        "required": false
      },
      {
        "name": "CardTypeInit",
        "label": "Hạng thực tế",
        "type": "text",
        "required": false
      },
      {
        "name": "CardTypeUseExpect",
        "label": "Hạng SD dự kiến",
        "type": "text",
        "required": false
      },
      {
        "name": "CardTypeInitExpect",
        "label": "Hạng thực dự kiến",
        "type": "text",
        "required": false
      },
      {
        "name": "PointCardRank",
        "label": "Điểm xét hạng",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountAvail",
        "label": "Doanh thu xét hạng",
        "type": "number",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "Hiệu lực đến",
        "type": "date",
        "required": false
      },
      {
        "name": "CardStatus",
        "label": "Trạng thái thẻ",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-card-transaction-in-crease",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdCardTransactionInCrease",
    "title": "Giao dịch tích điểm (Crd_CardTransactionInCrease)",
    "listPath": "/api/crd-card-tx-increase/search",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-card-tx-increase/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "AutoId",
    "filters": [
      {
        "name": "AutoId",
        "label": "AutoId",
        "type": "text"
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text"
      },
      {
        "name": "ViewerDLCode",
        "label": "ViewerDLCode",
        "type": "text"
      },
      {
        "name": "PeriodMonth",
        "label": "PeriodMonth",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "AutoId",
        "label": "Mã bút toán (AutoId)",
        "type": "number",
        "required": true
      },
      {
        "name": "RefNo",
        "label": "Mã tham chiếu (RefNo)",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberName",
        "label": "Tên hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCode",
        "label": "Mã đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "DealPointType",
        "label": "Loại giao dịch",
        "type": "text",
        "required": false
      },
      {
        "name": "PointChTotal",
        "label": "Điểm tăng ban đầu",
        "type": "number",
        "required": false
      },
      {
        "name": "PointRemain",
        "label": "Điểm còn lại FIFO",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountChTotal",
        "label": "Giá trị giao dịch (VNĐ)",
        "type": "number",
        "required": false
      },
      {
        "name": "PointExpiryDTime",
        "label": "Hạn sử dụng điểm",
        "type": "date",
        "required": false
      },
      {
        "name": "CreateDTimeUTC",
        "label": "Thời gian tạo UTC",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-card-transaction",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdCardTransaction",
    "title": "Giao dịch điểm thẻ (Crd_CardTransaction)",
    "listPath": "/api/crd-card-transaction/search",
    "listMethod": "POST",
    "createPath": "/api/crd-card-transaction/create",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-card-transaction/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "TransactionNo",
    "filters": [
      {
        "name": "CreateDTimeUTCFrom",
        "label": "CreateDTimeUTCFrom",
        "type": "date"
      },
      {
        "name": "CreateDTimeUTCTo",
        "label": "CreateDTimeUTCTo",
        "type": "date"
      },
      {
        "name": "EffDateStartFrom",
        "label": "EffDateStartFrom",
        "type": "date"
      },
      {
        "name": "EffDateStartTo",
        "label": "EffDateStartTo",
        "type": "date"
      },
      {
        "name": "UsePrmDTimeFrom",
        "label": "UsePrmDTimeFrom",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "TransactionNo",
        "label": "TransactionNo",
        "type": "text",
        "required": true
      },
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text",
        "required": false
      },
      {
        "name": "DealPointType",
        "label": "DealPointType",
        "type": "text",
        "required": false
      },
      {
        "name": "AmountChTotal",
        "label": "AmountChTotal",
        "type": "number",
        "required": false
      },
      {
        "name": "PointRef",
        "label": "PointRef",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyVisitChTotal",
        "label": "QtyVisitChTotal",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyPrChTotal",
        "label": "QtyPrChTotal",
        "type": "number",
        "required": false
      },
      {
        "name": "PrProgramCode",
        "label": "PrProgramCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-card-transaction-service-turn",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdCardTransactionServiceTurn",
    "title": "Giao dịch lượt dịch vụ (Crd_CardTransactionServiceTurn)",
    "listPath": "/api/crd-card-tx-serviceturn/search",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-card-tx-serviceturn/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "RefNo",
    "filters": [
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text"
      },
      {
        "name": "RefNo",
        "label": "RefNo",
        "type": "text"
      },
      {
        "name": "CreateDTimeFrom",
        "label": "CreateDTimeFrom",
        "type": "date"
      },
      {
        "name": "CreateDTimeTo",
        "label": "CreateDTimeTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "RefNo",
        "label": "Số tham chiếu RO",
        "type": "text",
        "required": true
      },
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberName",
        "label": "Tên hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "CardNo",
        "label": "Số thẻ",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCode",
        "label": "Mã đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "QtyVisitChTotal",
        "label": "Số lượt dịch vụ",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountAvailPrevious",
        "label": "Số dư khả dụng kỳ trước",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountUse",
        "label": "Tiền tiêu điểm RO",
        "type": "number",
        "required": false
      },
      {
        "name": "RoRepairAmount",
        "label": "Tổng tiền sửa chữa RO",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagPointUse",
        "label": "Trạng thái dùng điểm",
        "type": "text",
        "required": false
      },
      {
        "name": "CreateDTimeUTC",
        "label": "Thời gian tạo UTC",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-deal-ser-ro",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdDealSerRO",
    "title": "Giao dịch báo giá dịch vụ RO (Crd_DealSerRO)",
    "listPath": "/api/crd-deal-ser-ro/search",
    "listMethod": "GET",
    "createPath": "/api/crd-deal-ser-ro/add",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DealSerRONo",
    "filters": [
      {
        "name": "DealSerRONo",
        "label": "DealSerRONo",
        "type": "text"
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text"
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text"
      },
      {
        "name": "DealSerROStatus",
        "label": "DealSerROStatus",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "DealSerRONo",
        "label": "DealSerRONo",
        "type": "text",
        "required": true
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CarNo",
        "label": "CarNo",
        "type": "text",
        "required": false
      },
      {
        "name": "VIN",
        "label": "VIN",
        "type": "text",
        "required": false
      },
      {
        "name": "AmountUse",
        "label": "AmountUse",
        "type": "number",
        "required": false
      },
      {
        "name": "PointTotal",
        "label": "PointTotal",
        "type": "number",
        "required": false
      },
      {
        "name": "PointRankTotal",
        "label": "PointRankTotal",
        "type": "number",
        "required": false
      },
      {
        "name": "PointVoucher",
        "label": "PointVoucher",
        "type": "number",
        "required": false
      },
      {
        "name": "PointActualVoucher",
        "label": "PointActualVoucher",
        "type": "number",
        "required": false
      },
      {
        "name": "TotalDiscount",
        "label": "TotalDiscount",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagOnlyPoint",
        "label": "FlagOnlyPoint",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagNoServiceTurn",
        "label": "FlagNoServiceTurn",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      },
      {
        "name": "UserCode",
        "label": "UserCode",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-deal-use-promotion",
    "group": "4. Khuyến mãi & Voucher",
    "code": "CrdDealUsePromotion",
    "title": "Sử dụng ưu đãi (Crd_DealUsePromotion)",
    "listPath": "/api/crd-deal-use-promotion/search",
    "listMethod": "GET",
    "createPath": "/api/crd-deal-use-promotion/save",
    "createMethod": "POST",
    "updatePath": "/api/crd-deal-use-promotion/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DealUsePrmNo",
    "filters": [
      {
        "name": "DealCode",
        "label": "DealCode",
        "type": "text"
      },
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text"
      },
      {
        "name": "IDCardNo",
        "label": "IDCardNo",
        "type": "text"
      },
      {
        "name": "UsePrmDTimeFrom",
        "label": "UsePrmDTimeFrom",
        "type": "date"
      },
      {
        "name": "UsePrmDTimeTo",
        "label": "UsePrmDTimeTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "DealUsePrmNo",
        "label": "DealUsePrmNo",
        "type": "text",
        "required": true
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text",
        "required": false
      },
      {
        "name": "UsePrmDTime",
        "label": "UsePrmDTime",
        "type": "text",
        "required": false
      },
      {
        "name": "CardNo",
        "label": "CardNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CardType",
        "label": "CardType",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-change-info",
    "group": "2. Hội viên & Thẻ (Crd/Req)",
    "code": "CrdMemberChangeInfo",
    "title": "Yêu cầu đổi thông tin hội viên (Crd_MemberChangeInfo)",
    "listPath": "/api/crd-member-change-info/search",
    "listMethod": "GET",
    "createPath": "/api/crd-member-change-info/save",
    "createMethod": "POST",
    "updatePath": "/api/crd-member-change-info/save",
    "updateMethod": "POST",
    "deletePath": "/api/crd-member-change-info/delete",
    "deleteMethod": "DELETE",
    "exportPath": "/api/crd-member-change-info/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "RequestNo",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "RequestNo",
        "label": "RequestNo",
        "type": "text",
        "required": true
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCodeRequest",
        "label": "DLCodeRequest",
        "type": "text",
        "required": false
      },
      {
        "name": "RequestType",
        "label": "RequestType",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      },
      {
        "name": "RemarkHTV",
        "label": "RemarkHTV",
        "type": "text",
        "required": false
      },
      {
        "name": "AttachFilePath",
        "label": "AttachFilePath",
        "type": "text",
        "required": false
      },
      {
        "name": "AttachFileName",
        "label": "AttachFileName",
        "type": "text",
        "required": false
      },
      {
        "name": "AttachFileSize",
        "label": "AttachFileSize",
        "type": "number",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-column-change",
    "group": "2. Hội viên & Thẻ (Crd/Req)",
    "code": "CrdMemberColumnChange",
    "title": "Danh mục cột thay đổi hội viên (Crd_MemberColumnChange)",
    "listPath": "/api/crd-member-column-change/search",
    "listMethod": "GET",
    "createPath": "/api/crd-member-column-change/save",
    "createMethod": "POST",
    "updatePath": "/api/crd-member-column-change/save",
    "updateMethod": "POST",
    "deletePath": "/api/crd-member-column-change/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ColumnCode",
    "filters": [
      {
        "name": "ColumnCode",
        "label": "ColumnCode",
        "type": "text"
      },
      {
        "name": "ColumnName",
        "label": "ColumnName",
        "type": "text"
      },
      {
        "name": "FlagLinkMst",
        "label": "FlagLinkMst",
        "type": "text"
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ColumnCode",
        "label": "ColumnCode",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "ColumnName",
        "label": "ColumnName",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagLinkMst",
        "label": "FlagLinkMst",
        "type": "text",
        "required": false
      },
      {
        "name": "MasterName",
        "label": "MasterName",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-discount-transaction",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdMemberDiscountTransaction",
    "title": "Giao dịch chiết khấu hội viên (Crd_MemberDiscountTransaction)",
    "listPath": "/api/crd-member-discount-tx/search",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-member-discount-tx/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "AutoId",
    "filters": [
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text"
      },
      {
        "name": "RefNo",
        "label": "RefNo",
        "type": "text"
      },
      {
        "name": "CardTypeApply",
        "label": "CardTypeApply",
        "type": "text"
      },
      {
        "name": "CreateDateFrom",
        "label": "CreateDateFrom",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "AutoId",
        "label": "Mã GD chiết khấu",
        "type": "number",
        "required": true
      },
      {
        "name": "RefNo",
        "label": "Số chứng từ RO",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "CardNo",
        "label": "Số thẻ",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCode",
        "label": "Mã đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "CardTypeApply",
        "label": "Hạng áp dụng CK",
        "type": "text",
        "required": false
      },
      {
        "name": "PolicyCode",
        "label": "Mã chính sách",
        "type": "text",
        "required": false
      },
      {
        "name": "PolicyDiscountRate",
        "label": "Tỷ lệ chiết khấu (%)",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountForDC",
        "label": "Doanh thu tính chiết khấu",
        "type": "number",
        "required": false
      },
      {
        "name": "CreateDate",
        "label": "Ngày giao dịch",
        "type": "date",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-perform-add-point",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdMemberPerformAddPoint",
    "title": "Thực hiện tích điểm mua xe (Crd_MemberPerformAddPoint)",
    "listPath": "/api/crd-member-perform-addpoint/list",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "MemberNo",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": true
      },
      {
        "name": "MemberName",
        "label": "Họ và tên hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCodeRegis",
        "label": "Đại lý đăng ký",
        "type": "text",
        "required": false
      },
      {
        "name": "CarNo",
        "label": "Biển số xe",
        "type": "text",
        "required": false
      },
      {
        "name": "VIN",
        "label": "Số khung (VIN)",
        "type": "text",
        "required": false
      },
      {
        "name": "CardTypeUse",
        "label": "Hạng thẻ SD",
        "type": "text",
        "required": false
      },
      {
        "name": "PointBuyCar",
        "label": "Điểm tặng mua xe mới",
        "type": "number",
        "required": false
      },
      {
        "name": "PointAvail",
        "label": "Điểm khả dụng",
        "type": "number",
        "required": false
      },
      {
        "name": "MemberStatus",
        "label": "Trạng thái hội viên",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-perform-birhday",
    "group": "3. Giao dịch & Tích điểm",
    "code": "CrdMemberPerformBirhday",
    "title": "Tặng điểm & Voucher sinh nhật (Crd_MemberPerformBirhday)",
    "listPath": "/api/crd-member-perform-birthday/list",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "BirthPolicyNo",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "BirthPolicyNo",
        "label": "Mã chính sách sinh nhật",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "Hiệu lực từ",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "Hiệu lực đến",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagPoint",
        "label": "Áp dụng tặng điểm",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Ghi chú chính sách",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member",
    "group": "2. Hội viên & Thẻ (Crd/Req)",
    "code": "CrdMember",
    "title": "Hội viên Loyalty (Crd_Member)",
    "listPath": "/api/crd-member/search",
    "listMethod": "POST",
    "createPath": "/api/crd-member/save",
    "createMethod": "POST",
    "updatePath": "/api/crd-member/save",
    "updateMethod": "POST",
    "deletePath": "/api/crd-member/delete",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-member/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "MemberNo",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "RegistrationDateFrom",
        "label": "RegistrationDateFrom",
        "type": "date"
      },
      {
        "name": "RegistrationDateTo",
        "label": "RegistrationDateTo",
        "type": "date"
      },
      {
        "name": "MemberActiveDateFrom",
        "label": "MemberActiveDateFrom",
        "type": "date"
      },
      {
        "name": "MemberActiveDateTo",
        "label": "MemberActiveDateTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text",
        "required": true
      },
      {
        "name": "OldMemberNo",
        "label": "OldMemberNo",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCodeRegis",
        "label": "DLCodeRegis",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCodeExceptionally",
        "label": "DLCodeExceptionally",
        "type": "text",
        "required": false
      },
      {
        "name": "RegistrationDate",
        "label": "RegistrationDate",
        "type": "date",
        "required": false
      },
      {
        "name": "CustomerCode",
        "label": "CustomerCode",
        "type": "text",
        "required": false
      },
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DistrictCode",
        "label": "DistrictCode",
        "type": "text",
        "required": false
      },
      {
        "name": "UserCode_Member",
        "label": "UserCode_Member",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberName",
        "label": "MemberName",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberGender",
        "label": "MemberGender",
        "type": "text",
        "required": false
      },
      {
        "name": "IDCardNo",
        "label": "IDCardNo",
        "type": "text",
        "required": false
      },
      {
        "name": "PhoneNo",
        "label": "PhoneNo",
        "type": "text",
        "required": false
      },
      {
        "name": "DateOfBirth",
        "label": "DateOfBirth",
        "type": "date",
        "required": false
      },
      {
        "name": "MemAddress",
        "label": "MemAddress",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-voucher",
    "group": "4. Khuyến mãi & Voucher",
    "code": "CrdMemberVoucher",
    "title": "Voucher hội viên (Crd_MemberVoucher)",
    "listPath": "/api/crd-member-voucher/list",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "/api/crd-member-voucher/update",
    "updateMethod": "PUT",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-member-voucher-tx/export-rpt",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "VoucherNo",
    "filters": [
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": true
      },
      {
        "name": "VoucherNo",
        "label": "Mã Voucher",
        "type": "text",
        "required": true
      },
      {
        "name": "PointVCLimit",
        "label": "Hạn mức điểm/lần",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyUseVCLimit",
        "label": "Giới hạn lượt dùng",
        "type": "number",
        "required": false
      },
      {
        "name": "PointExpireDate",
        "label": "Ngày hết hạn",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "crd-member-voucher-transaction",
    "group": "4. Khuyến mãi & Voucher",
    "code": "CrdMemberVoucherTransaction",
    "title": "Giao dịch Voucher hội viên (Crd_MemberVoucherTransaction)",
    "listPath": "/api/crd-member-voucher-transaction/search",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/crd-member-voucher-transaction/export-rpt",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "AutoId",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "AutoId",
        "label": "Mã GD Voucher",
        "type": "number",
        "required": true
      },
      {
        "name": "RefNo",
        "label": "Số tham chiếu",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberNo",
        "label": "Mã hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "MemberName",
        "label": "Tên hội viên",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCode",
        "label": "Mã đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "PrmVoucherCode",
        "label": "Mã CT Voucher",
        "type": "text",
        "required": false
      },
      {
        "name": "DealPointType",
        "label": "Loại GD Voucher",
        "type": "text",
        "required": false
      },
      {
        "name": "PointChTotal",
        "label": "Biến động điểm Voucher",
        "type": "number",
        "required": false
      },
      {
        "name": "PointVCRemain",
        "label": "Điểm Voucher còn lại",
        "type": "number",
        "required": false
      },
      {
        "name": "CreateDate",
        "label": "Ngày tạo",
        "type": "date",
        "required": false
      }
    ]
  },
  {
    "id": "customer-dynamic-field",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "CustomerDynamicField",
    "title": "Cấu hình trường động khách hàng (Customer_DynamicField)",
    "listPath": "/api/customer-dynamic-field/get",
    "listMethod": "GET",
    "createPath": "/api/customer-dynamic-field/save",
    "createMethod": "POST",
    "updatePath": "/api/customer-dynamic-field/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Customer_DynamicField",
    "extraWrap": {
      "Lst_Customer_DynamicField": []
    },
    "keyParam": "OrgID",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "Mã Tổ chức (OrgID)",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "Detail",
        "label": "Cấu hình JSON trường mở rộng",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "inv-ftemp-print",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "InvFTempPrint",
    "title": "Danh mục mẫu in chứng từ (InvF_TempPrint)",
    "listPath": "/api/invf-temp-print/get",
    "listMethod": "GET",
    "createPath": "/api/invf-temp-print/save",
    "createMethod": "POST",
    "updatePath": "/api/invf-temp-print/save",
    "updateMethod": "POST",
    "deletePath": "/api/invf-temp-print/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "IF_TempPrintNo",
    "filters": [
      {
        "name": "IF_TempPrintNo",
        "label": "IF_TempPrintNo",
        "type": "text"
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "TempPrintType",
        "label": "TempPrintType",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "IF_TempPrintNo",
        "label": "IF_TempPrintNo",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "TempPrintType",
        "label": "TempPrintType",
        "type": "text",
        "required": false
      },
      {
        "name": "IF_TempPrintName",
        "label": "IF_TempPrintName",
        "type": "text",
        "required": false
      },
      {
        "name": "LogoFilePath",
        "label": "LogoFilePath",
        "type": "text",
        "required": false
      },
      {
        "name": "BackgroundFilePath",
        "label": "BackgroundFilePath",
        "type": "text",
        "required": false
      },
      {
        "name": "TempPrintBody",
        "label": "TempPrintBody",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTName",
        "label": "NNTName",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTAddress",
        "label": "NNTAddress",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTPhone",
        "label": "NNTPhone",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTFax",
        "label": "NNTFax",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTEmail",
        "label": "NNTEmail",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTWebsite",
        "label": "NNTWebsite",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTBankName",
        "label": "NNTBankName",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTAccNo",
        "label": "NNTAccNo",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "map-dealer-cporg",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MapDealerCPOrg",
    "title": "Ánh xạ Đại lý - Tổ chức (Map_DealerCP_Org)",
    "listPath": "/api/map-dealer-cp-org/get",
    "listMethod": "GET",
    "createPath": "/api/map-dealer-cp-org/save",
    "createMethod": "POST",
    "updatePath": "/api/map-dealer-cp-org/save",
    "updateMethod": "POST",
    "deletePath": "/api/map-dealer-cp-org/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DLCPCode",
    "filters": [
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "DLCPCode",
        "label": "Mã Đại lý (DLCPCode)",
        "type": "text",
        "required": true
      },
      {
        "name": "DLCPName",
        "label": "Tên Đại lý 3S",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "Mã Tổ chức (OrgID)",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "mnnt_MST",
        "label": "Mã số thuế đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "map-dealer-discount",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MapDealerDiscount",
    "title": "Ánh xạ Đại lý - Mã chiết khấu (Map_DealerDiscount)",
    "listPath": "/api/map-dealer-discount/get",
    "listMethod": "GET",
    "createPath": "/api/map-dealer-discount/save",
    "createMethod": "POST",
    "updatePath": "/api/map-dealer-discount/save",
    "updateMethod": "POST",
    "deletePath": "/api/map-dealer-discount/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DLCode",
    "filters": [
      {
        "name": "DLCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "DiscountCode",
        "label": "Mã chính sách chiết khấu",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "DLCode",
        "label": "Mã đại lý (DLCode)",
        "type": "text",
        "required": true
      },
      {
        "name": "DealerName",
        "label": "Tên đại lý 3S áp dụng",
        "type": "text",
        "required": false
      },
      {
        "name": "DiscountCode",
        "label": "Mã chính sách chiết khấu",
        "type": "text",
        "required": true
      },
      {
        "name": "DiscountRatePct",
        "label": "Tỷ lệ chiết khấu (%)",
        "type": "number",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "Ngày bắt đầu hiệu lực",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "map-query-dealer-member",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MapQueryDealerMember",
    "title": "Đại lý truy vấn hội viên (Map_QueryDealer_Member)",
    "listPath": "/api/map-query-dealer-member/get",
    "listMethod": "GET",
    "createPath": "/api/map-query-dealer-member/create",
    "createMethod": "POST",
    "updatePath": "/api/map-query-dealer-member/save",
    "updateMethod": "PUT",
    "deletePath": "/api/map-query-dealer-member/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DLCPCode",
    "filters": [
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text",
        "required": true
      },
      {
        "name": "MemberNo",
        "label": "MemberNo",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "QueryDate",
        "label": "QueryDate",
        "type": "date",
        "required": false
      },
      {
        "name": "PhoneNo",
        "label": "PhoneNo",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "Map_QueryDealer_Member",
        "label": "Map_QueryDealer_Member",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "map-user-in-notify-type",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MapUserInNotifyType",
    "title": "Phân quyền nhận thông báo (Map_UserInNotifyType)",
    "listPath": "/api/map-user-in-notify-type/get",
    "listMethod": "GET",
    "createPath": "/api/map-user-in-notify-type/save",
    "createMethod": "POST",
    "updatePath": "/api/map-user-in-notify-type/save",
    "updateMethod": "POST",
    "deletePath": "/api/mst-manage-notify/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Map_UserInNotifyType",
    "extraWrap": {},
    "keyParam": "UserCode",
    "filters": [
      {
        "name": "UserCode",
        "label": "Tài khoản nhận",
        "type": "text"
      },
      {
        "name": "NotifyType",
        "label": "Loại thông báo",
        "type": "text"
      },
      {
        "name": "FlagNotify",
        "label": "Bật thông báo",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "UserCode",
        "label": "Tài khoản nhận thông báo",
        "type": "text",
        "required": true
      },
      {
        "name": "UserName",
        "label": "Họ tên người nhận",
        "type": "text",
        "required": false
      },
      {
        "name": "NotifyType",
        "label": "Mã loại thông báo",
        "type": "text",
        "required": true
      },
      {
        "name": "NotifyDesc",
        "label": "Mô tả kênh thông báo",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagNotify",
        "label": "Bật nhận thông báo (1/0)",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-agent",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstAgent",
    "title": "Danh mục Đại lý/Agent (Mst_Agent)",
    "listPath": "/api/mst-agent/get",
    "listMethod": "GET",
    "createPath": "/api/mst-agent/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-agent/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-agent/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "AgentCode",
    "filters": [
      {
        "name": "AgentCode",
        "label": "AgentCode",
        "type": "text"
      },
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text"
      },
      {
        "name": "DistrictCode",
        "label": "DistrictCode",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "AgentCode",
        "label": "Mã Agent",
        "type": "text",
        "required": true
      },
      {
        "name": "AgentName",
        "label": "Tên Agent",
        "type": "text",
        "required": true
      },
      {
        "name": "ProvinceCode",
        "label": "Mã Tỉnh/TP",
        "type": "text",
        "required": false
      },
      {
        "name": "DistrictCode",
        "label": "Mã Quận/Huyện",
        "type": "text",
        "required": false
      },
      {
        "name": "AgentAddress",
        "label": "Địa chỉ",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-area",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstArea",
    "title": "Danh mục Khu vực (Mst_Area)",
    "listPath": "/api/mst-area/get",
    "listMethod": "GET",
    "createPath": "/api/mst-area/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-area/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_Area",
    "extraWrap": {
      "Lst_Mst_Area": []
    },
    "keyParam": "AreaCode",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "AreaCode",
        "label": "AreaCode",
        "type": "text"
      },
      {
        "name": "AreaCodeParent",
        "label": "AreaCodeParent",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "AreaCode",
        "label": "AreaCode",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "AreaCodeParent",
        "label": "AreaCodeParent",
        "type": "text",
        "required": false
      },
      {
        "name": "AreaName",
        "label": "AreaName",
        "type": "text",
        "required": false
      },
      {
        "name": "AreaDesc",
        "label": "AreaDesc",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-birth-policy",
    "group": "5. Chính sách & Tham số",
    "code": "MstBirthPolicy",
    "title": "Chính sách Sinh nhật (Mst_BirthPolicy)",
    "listPath": "/api/mst-birth-policy/get",
    "listMethod": "GET",
    "createPath": "/api/mst-birth-policy/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-birth-policy/save",
    "updateMethod": "POST",
    "deletePath": "/api/mst-birth-policy/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_BirthPolicy",
    "extraWrap": {
      "Lst_Mst_BirthPolicyDtl": []
    },
    "keyParam": "BirthPolicyNo",
    "filters": [
      {
        "name": "BirthPolicyNo",
        "label": "BirthPolicyNo",
        "type": "text"
      },
      {
        "name": "ParamPrType",
        "label": "ParamPrType",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "FlagPoint",
        "label": "FlagPoint",
        "type": "text"
      },
      {
        "name": "FlagVoucher",
        "label": "FlagVoucher",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "BirthPolicyNo",
        "label": "BirthPolicyNo",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "ParamPrType",
        "label": "ParamPrType",
        "type": "text",
        "required": false
      },
      {
        "name": "BirthPolicyName",
        "label": "BirthPolicyName",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagPoint",
        "label": "FlagPoint",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagVoucher",
        "label": "FlagVoucher",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-car-brand",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstCarBrand",
    "title": "Danh mục Nhãn hiệu xe (Mst_CarBrand)",
    "listPath": "/api/mst-car-brand/get",
    "listMethod": "GET",
    "createPath": "/api/mst-car-brand/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-car-brand/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-car-brand/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "BrandCode",
    "filters": [
      {
        "name": "BrandCode",
        "label": "Mã nhãn hiệu",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "BrandCode",
        "label": "Mã nhãn hiệu xe",
        "type": "text",
        "required": true
      },
      {
        "name": "BrandName",
        "label": "Tên nhãn hiệu xe",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới (NetworkID)",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Mô tả / Ghi chú thương hiệu",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-card-type",
    "group": "5. Chính sách & Tham số",
    "code": "MstCardType",
    "title": "Danh mục Hạng thẻ (Mst_CardType)",
    "listPath": "/api/mst-card-type/get",
    "listMethod": "POST",
    "createPath": "/api/mst-card-type/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-card-type/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-card-type/delete",
    "deleteMethod": "POST",
    "exportPath": "/api/mst-card-type/export",
    "wrapMode": "object",
    "wrapKey": "Mst_CardType",
    "extraWrap": {},
    "keyParam": "CardType",
    "filters": [
      {
        "name": "CardType",
        "label": "Mã hạng thẻ",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "CardType",
        "label": "Mã hạng thẻ (I/N/S/G/P)",
        "type": "text",
        "required": true
      },
      {
        "name": "CardTypeName",
        "label": "Tên hạng thẻ thành viên",
        "type": "text",
        "required": true
      },
      {
        "name": "Value",
        "label": "Thứ tự cấp bậc hạng",
        "type": "number",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới (NetworkID)",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-car-model",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstCarModel",
    "title": "Danh mục Dòng xe (Mst_CarModel)",
    "listPath": "/api/mst-car-model/get",
    "listMethod": "GET",
    "createPath": "/api/mst-car-model/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-car-model/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-car-model/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ModelCode",
    "filters": [
      {
        "name": "ModelCode",
        "label": "ModelCode",
        "type": "text"
      },
      {
        "name": "BrandCode",
        "label": "BrandCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ModelCode",
        "label": "ModelCode",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "BrandCode",
        "label": "BrandCode",
        "type": "text",
        "required": false
      },
      {
        "name": "ModelName",
        "label": "ModelName",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-column-config",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "MstColumnConfig",
    "title": "Cấu hình Cột hiển thị (Mst_ColumnConfig)",
    "listPath": "/api/mst-column-config/get",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "/api/mst-column-config/update",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ColumnConfigGrpCode",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "ColumnConfigGrpCode",
        "label": "ColumnConfigGrpCode",
        "type": "text"
      },
      {
        "name": "TableName",
        "label": "TableName",
        "type": "text"
      },
      {
        "name": "ColumnName",
        "label": "ColumnName",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "ColumnConfigGrpCode",
        "label": "ColumnConfigGrpCode",
        "type": "text",
        "required": false
      },
      {
        "name": "TableName",
        "label": "TableName",
        "type": "text",
        "required": false
      },
      {
        "name": "ColumnName",
        "label": "ColumnName",
        "type": "text",
        "required": false
      },
      {
        "name": "ColumnFormat",
        "label": "ColumnFormat",
        "type": "text",
        "required": false
      },
      {
        "name": "ColumnDesc",
        "label": "ColumnDesc",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-country",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstCountry",
    "title": "Danh mục Quốc gia (Mst_Country)",
    "listPath": "/api/mst-country/get",
    "listMethod": "GET",
    "createPath": "/api/mst-country/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-country/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-country/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "CountryCode",
    "filters": [
      {
        "name": "CountryCode",
        "label": "CountryCode",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "CountryCode",
        "label": "Mã quốc gia",
        "type": "text",
        "required": true
      },
      {
        "name": "CountryName",
        "label": "Tên quốc gia",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-customer-group",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstCustomerGroup",
    "title": "Danh mục Nhóm khách hàng (Mst_CustomerGroup)",
    "listPath": "/api/mst-customer-group/get",
    "listMethod": "POST",
    "createPath": "/api/mst-customer-group/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-customer-group/save",
    "updateMethod": "POST",
    "deletePath": "/api/mst-customer-group/delete",
    "deleteMethod": "POST",
    "exportPath": "/api/mst-customer-group/export",
    "wrapMode": "object",
    "wrapKey": "Mst_CustomerGroup",
    "extraWrap": {
      "Lst_Mst_CustomerGroup": [],
      "Lst_Mst_CustomerGroupImages": []
    },
    "keyParam": "CustomerGrpCode",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "CustomerGrpCode",
        "label": "CustomerGrpCode",
        "type": "text"
      },
      {
        "name": "CustomerGrpCodeParent",
        "label": "CustomerGrpCodeParent",
        "type": "text"
      },
      {
        "name": "CustomerGrpName",
        "label": "CustomerGrpName",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerGrpCode",
        "label": "CustomerGrpCode",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerGrpCodeParent",
        "label": "CustomerGrpCodeParent",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerGrpName",
        "label": "CustomerGrpName",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerGrpDesc",
        "label": "CustomerGrpDesc",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-customer-in-area",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstCustomerInArea",
    "title": "Khách hàng theo Khu vực (Mst_CustomerInArea)",
    "listPath": "/api/mst-customer-in-area/get",
    "listMethod": "GET",
    "createPath": "/api/mst-customer-in-area/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-customer-in-area/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Mst_CustomerInArea",
    "extraWrap": {},
    "keyParam": "CustomerCodeSys",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "CustomerCodeSys",
        "label": "CustomerCodeSys",
        "type": "text"
      },
      {
        "name": "AreaCode",
        "label": "AreaCode",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "Mã Tổ chức (OrgID)",
        "type": "text",
        "required": true
      },
      {
        "name": "CustomerCodeSys",
        "label": "Mã KH hệ thống",
        "type": "text",
        "required": true
      },
      {
        "name": "AreaCode",
        "label": "Mã vùng thị trường",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "mc_CustomerName",
        "label": "Tên khách hàng",
        "type": "text",
        "required": false
      },
      {
        "name": "ma_AreaName",
        "label": "Tên vùng thị trường",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-customer-in-customer-group",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstCustomerInCustomerGroup",
    "title": "Khách hàng trong Nhóm KH (Mst_CustomerInCustomerGroup)",
    "listPath": "/api/mst-customer-in-customer-group/get",
    "listMethod": "GET",
    "createPath": "/api/mst-customer-in-customer-group/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-customer-in-customer-group/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Mst_CustomerInCustomerGroup",
    "extraWrap": {},
    "keyParam": "CustomerCodeSys",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "CustomerGrpCode",
        "label": "CustomerGrpCode",
        "type": "text"
      },
      {
        "name": "CustomerCodeSys",
        "label": "CustomerCodeSys",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "Mã Tổ chức (OrgID)",
        "type": "text",
        "required": true
      },
      {
        "name": "CustomerGrpCode",
        "label": "Mã nhóm khách hàng",
        "type": "text",
        "required": true
      },
      {
        "name": "CustomerCodeSys",
        "label": "Mã KH hệ thống",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "mc_CustomerName",
        "label": "Tên khách hàng",
        "type": "text",
        "required": false
      },
      {
        "name": "mcg_CustomerGrpName",
        "label": "Tên nhóm KH",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-customer",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstCustomer",
    "title": "Danh mục Khách hàng (Mst_Customer)",
    "listPath": "/api/mst-customer/get",
    "listMethod": "POST",
    "createPath": "/api/mst-customer/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-customer/save",
    "updateMethod": "POST",
    "deletePath": "/api/mst-customer/delete",
    "deleteMethod": "POST",
    "exportPath": "/api/mst-customer/export",
    "wrapMode": "object",
    "wrapKey": "Mst_Customer",
    "extraWrap": {
      "Lst_Mst_Customer": [],
      "Lst_Mst_CustomerInCustomerGroup": [],
      "Lst_UserOwner_Customer": [],
      "Lst_Mst_CustomerInArea": [],
      "Lst_Customer_InCustomer": []
    },
    "keyParam": "CustomerCodeSys",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "CustomerCodeSys",
        "label": "CustomerCodeSys",
        "type": "text"
      },
      {
        "name": "CustomerCode",
        "label": "CustomerCode",
        "type": "text"
      },
      {
        "name": "CustomerName",
        "label": "CustomerName",
        "type": "text"
      },
      {
        "name": "CustomerPhone",
        "label": "CustomerPhone",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerCodeSys",
        "label": "CustomerCodeSys",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerCode",
        "label": "CustomerCode",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerType",
        "label": "CustomerType",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerGrpCode",
        "label": "CustomerGrpCode",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerSourceCode",
        "label": "CustomerSourceCode",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerName",
        "label": "CustomerName",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerNameEN",
        "label": "CustomerNameEN",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerGender",
        "label": "CustomerGender",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerPhoneNo",
        "label": "CustomerPhoneNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerMobilePhone",
        "label": "CustomerMobilePhone",
        "type": "text",
        "required": false
      },
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DistrictCode",
        "label": "DistrictCode",
        "type": "text",
        "required": false
      },
      {
        "name": "WardCode",
        "label": "WardCode",
        "type": "text",
        "required": false
      },
      {
        "name": "AreaCode",
        "label": "AreaCode",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerAvatarName",
        "label": "CustomerAvatarName",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-dealer-cp",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstDealerCP",
    "title": "Danh mục Đại lý (Mst_DealerCP)",
    "listPath": "/api/mst-dealercp/get",
    "listMethod": "POST",
    "createPath": "/api/mst-dealercp/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-dealercp/update",
    "updateMethod": "PUT",
    "deletePath": "/api/mst-dealercp/delete",
    "deleteMethod": "DELETE",
    "exportPath": "/api/mst-dealercp/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DLCPCode",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "DLCPCode",
        "label": "Mã Đại lý 3S",
        "type": "text",
        "required": true
      },
      {
        "name": "DLCPName",
        "label": "Tên Đại lý 3S",
        "type": "text",
        "required": true
      },
      {
        "name": "OrgID",
        "label": "Mã Tổ chức (OrgID)",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCPCodeParent",
        "label": "Đại lý cấp cha",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCPPhoneNo",
        "label": "Số hotline đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "MST",
        "label": "Mã số thuế",
        "type": "text",
        "required": false
      },
      {
        "name": "ContactEmail",
        "label": "Email liên hệ",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagBirthPoints",
        "label": "Tặng điểm sinh nhật (1/0)",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Ghi chú",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-district",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstDistrict",
    "title": "Danh mục Quận/Huyện (Mst_District)",
    "listPath": "/api/mst-district/get",
    "listMethod": "GET",
    "createPath": "/api/mst-district/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-district/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-district/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DistrictCode",
    "filters": [
      {
        "name": "ProvinceCode",
        "label": "Mã Tỉnh/TP",
        "type": "text"
      },
      {
        "name": "DistrictCode",
        "label": "Mã Quận/Huyện",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "DistrictCode",
        "label": "Mã Quận/Huyện",
        "type": "text",
        "required": true
      },
      {
        "name": "DistrictName",
        "label": "Tên Quận/Huyện",
        "type": "text",
        "required": true
      },
      {
        "name": "ProvinceCode",
        "label": "Mã Tỉnh/Thành phố",
        "type": "text",
        "required": true
      },
      {
        "name": "mp_ProvinceName",
        "label": "Tên Tỉnh/Thành phố",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới (NetworkID)",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-expense-type",
    "group": "5. Chính sách & Tham số",
    "code": "MstExpenseType",
    "title": "Danh mục Đối tượng Thanh toán (Mst_ExpenseType)",
    "listPath": "/api/mst-expense-type/get",
    "listMethod": "GET",
    "createPath": "/api/mst-expense-type/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-expense-type/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-expense-type/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ExpenseType",
    "filters": [
      {
        "name": "ExpenseType",
        "label": "Mã đối tượng thanh toán",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ExpenseType",
        "label": "Mã đối tượng thanh toán",
        "type": "text",
        "required": true
      },
      {
        "name": "ExpenseTypeName",
        "label": "Tên đối tượng thanh toán",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới (NetworkID)",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Mô tả phạm vi tính điểm",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-gov-idtype",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstGovIDType",
    "title": "Loại giấy tờ tùy thân (Mst_GovIDType)",
    "listPath": "/api/mst-gov-id-type/get",
    "listMethod": "GET",
    "createPath": "/api/mst-gov-id-type/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-gov-id-type/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-gov-id-type/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "GovIDType",
    "filters": [
      {
        "name": "GovIDType",
        "label": "Mã loại giấy tờ",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "GovIDType",
        "label": "Mã loại giấy tờ tùy thân",
        "type": "text",
        "required": true
      },
      {
        "name": "GovIDTypeName",
        "label": "Tên loại giấy tờ (CCCD/CMND/HC)",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới (NetworkID)",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Quy chuẩn định danh & ghi chú",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-nnt",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstNnt",
    "title": "Danh mục Doanh nghiệp / Đại lý (Mst_NNT)",
    "listPath": "/api/mst-nnt/get",
    "listMethod": "POST",
    "createPath": "/api/mst-nnt/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-nnt/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-nnt/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "MST",
    "filters": [
      {
        "name": "MST",
        "label": "MST",
        "type": "text"
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      },
      {
        "name": "NNTFullName",
        "label": "NNTFullName",
        "type": "text"
      },
      {
        "name": "MSTParent",
        "label": "MSTParent",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "MST",
        "label": "MST",
        "type": "text",
        "required": true
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTFullName",
        "label": "NNTFullName",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTShortName",
        "label": "NNTShortName",
        "type": "text",
        "required": false
      },
      {
        "name": "MSTParent",
        "label": "MSTParent",
        "type": "text",
        "required": false
      },
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DistrictCode",
        "label": "DistrictCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTAddress",
        "label": "NNTAddress",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTMobile",
        "label": "NNTMobile",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTPhone",
        "label": "NNTPhone",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTFax",
        "label": "NNTFax",
        "type": "text",
        "required": false
      },
      {
        "name": "PresentBy",
        "label": "PresentBy",
        "type": "text",
        "required": false
      },
      {
        "name": "BusinessRegNo",
        "label": "BusinessRegNo",
        "type": "text",
        "required": false
      },
      {
        "name": "NNTPosition",
        "label": "NNTPosition",
        "type": "text",
        "required": false
      },
      {
        "name": "PresentIDNo",
        "label": "PresentIDNo",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-org",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "MstOrg",
    "title": "Danh mục Tổ chức (Mst_Org)",
    "listPath": "/api/mst-org/get",
    "listMethod": "GET",
    "createPath": "/api/mst-org/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-org/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-org/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "OrgBUCode",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "OrgParent",
        "label": "OrgParent",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "MST",
        "label": "MST",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgParent",
        "label": "OrgParent",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgBUCode",
        "label": "OrgBUCode",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgBUPattern",
        "label": "OrgBUPattern",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgLevel",
        "label": "OrgLevel",
        "type": "number",
        "required": false
      },
      {
        "name": "MST",
        "label": "MST",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-param-promotion",
    "group": "5. Chính sách & Tham số",
    "code": "MstParamPromotion",
    "title": "Tham số Chương trình Ưu đãi (Mst_ParamPromotion)",
    "listPath": "/api/mst-param-promotion/get",
    "listMethod": "GET",
    "createPath": "/api/mst-param-promotion/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-param-promotion/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Mst_ParamPromotion",
    "extraWrap": {},
    "keyParam": "PrProgramCode",
    "filters": [
      {
        "name": "PrProgramCode",
        "label": "PrProgramCode",
        "type": "text"
      },
      {
        "name": "ParamPrType",
        "label": "ParamPrType",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PrProgramCode",
        "label": "PrProgramCode",
        "type": "text",
        "required": true
      },
      {
        "name": "ParamPrType",
        "label": "ParamPrType",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "PrProgramName",
        "label": "PrProgramName",
        "type": "text",
        "required": false
      },
      {
        "name": "QtyDateBefore",
        "label": "QtyDateBefore",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyDateAfter",
        "label": "QtyDateAfter",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-param-sys",
    "group": "5. Chính sách & Tham số",
    "code": "MstParamSys",
    "title": "Tham số Hệ thống (Mst_ParamSys)",
    "listPath": "/api/mst-param-sys/get",
    "listMethod": "GET",
    "createPath": "/api/mst-param-sys/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-param-sys/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ParamCode",
    "filters": [
      {
        "name": "ParamCode",
        "label": "ParamCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ParamCode",
        "label": "Mã tham số hệ thống",
        "type": "text",
        "required": true
      },
      {
        "name": "ParamValue",
        "label": "Giá trị tham số",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-policy-expense-type",
    "group": "5. Chính sách & Tham số",
    "code": "MstPolicyExpenseType",
    "title": "Chính sách Đối tượng Thanh toán (Mst_PolicyExpenseType)",
    "listPath": "/api/mst-policy-expense-type/get",
    "listMethod": "GET",
    "createPath": "/api/mst-policy-expense-type/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-policy-expense-type/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Mst_PolicyExpenseType",
    "extraWrap": {},
    "keyParam": "PolicyExpenseTypeNo",
    "filters": [
      {
        "name": "PolicyExpenseTypeNo",
        "label": "PolicyExpenseTypeNo",
        "type": "text"
      },
      {
        "name": "ExpenseType",
        "label": "ExpenseType",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PolicyExpenseTypeNo",
        "label": "PolicyExpenseTypeNo",
        "type": "text",
        "required": true
      },
      {
        "name": "ExpenseType",
        "label": "ExpenseType",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "ExpenseTypeNameActual",
        "label": "ExpenseTypeNameActual",
        "type": "text",
        "required": false
      },
      {
        "name": "ExpenseTypeName",
        "label": "ExpenseTypeName",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagPoint",
        "label": "FlagPoint",
        "type": "text",
        "required": false
      },
      {
        "name": "AmountRate",
        "label": "AmountRate",
        "type": "number",
        "required": false
      },
      {
        "name": "MaxRankReviewPoint",
        "label": "MaxRankReviewPoint",
        "type": "number",
        "required": false
      },
      {
        "name": "MaxAccumulationPoint",
        "label": "MaxAccumulationPoint",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagCountService",
        "label": "FlagCountService",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagPointRank",
        "label": "FlagPointRank",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagDiscount",
        "label": "FlagDiscount",
        "type": "text",
        "required": false
      },
      {
        "name": "DiscountRate",
        "label": "DiscountRate",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-policy-money-to-point-service",
    "group": "5. Chính sách & Tham số",
    "code": "MstPolicyMoneyToPointService",
    "title": "Chính sách Quy đổi Tiền → Điểm DV (Mst_PolicyMoneyToPointService)",
    "listPath": "/api/mst-policy-money-to-point-service/get",
    "listMethod": "GET",
    "createPath": "/api/mst-policy-money-to-point-service/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-policy-money-to-point-service/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_PolicyMoneyToPointService",
    "extraWrap": {
      "Lst_Mst_PolicyMoneyToPointServiceDtl": []
    },
    "keyParam": "PolicyCode",
    "filters": [
      {
        "name": "PolicyCode",
        "label": "PolicyCode",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PolicyCode",
        "label": "PolicyCode",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-promotion-program",
    "group": "4. Khuyến mãi & Voucher",
    "code": "MstPromotionProgram",
    "title": "Chương trình Ưu đãi (Mst_PromotionProgram)",
    "listPath": "/api/mst-promotion-program/get",
    "listMethod": "GET",
    "createPath": "/api/mst-promotion-program/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-promotion-program/save",
    "updateMethod": "POST",
    "deletePath": "/api/mst-promotion-program/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_PromotionProgram",
    "extraWrap": {
      "Lst_Mst_PromotionProgramDtl": [],
      "Lst_Mst_PromotionProgramSpec": []
    },
    "keyParam": "PrProgramCode",
    "filters": [
      {
        "name": "PrProgramCode",
        "label": "PrProgramCode",
        "type": "text"
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "FlagAllDL",
        "label": "FlagAllDL",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PrProgramCode",
        "label": "PrProgramCode",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "PrProgramName",
        "label": "PrProgramName",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "ListDealer",
        "label": "ListDealer",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagAllDL",
        "label": "FlagAllDL",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-province",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstProvince",
    "title": "Danh mục Tỉnh/Thành phố (Mst_Province)",
    "listPath": "/api/mst-province/get",
    "listMethod": "GET",
    "createPath": "/api/mst-province/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-province/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-province/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ProvinceCode",
    "filters": [
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ProvinceCode",
        "label": "Mã Tỉnh/Thành phố",
        "type": "text",
        "required": true
      },
      {
        "name": "ProvinceName",
        "label": "Tên Tỉnh/Thành phố",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-purchase-type",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstPurchaseType",
    "title": "Danh mục Loại hình mua xe (Mst_PurchaseType)",
    "listPath": "/api/mst-purchase-type/get",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "PurchaseType",
    "filters": [
      {
        "name": "PurchaseType",
        "label": "PurchaseType",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PurchaseType",
        "label": "Mã loại hình mua xe",
        "type": "text",
        "required": true
      },
      {
        "name": "PurchaseTypeName",
        "label": "Tên loại hình mua xe",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Ghi chú nghiệp vụ",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-rank-policy",
    "group": "5. Chính sách & Tham số",
    "code": "MstRankPolicy",
    "title": "Chính sách Xếp hạng Thẻ (Mst_RankPolicy)",
    "listPath": "/api/mst-rank-policy/get",
    "listMethod": "GET",
    "createPath": "/api/mst-rank-policy/save",
    "createMethod": "POST",
    "updatePath": "/api/mst-rank-policy/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Mst_RankPolicy",
    "extraWrap": {},
    "keyParam": "CardType",
    "filters": [
      {
        "name": "CardType",
        "label": "CardType",
        "type": "text"
      },
      {
        "name": "RankPolicyCode",
        "label": "RankPolicyCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "CardType",
        "label": "CardType",
        "type": "text",
        "required": true
      },
      {
        "name": "RankPolicyCode",
        "label": "RankPolicyCode",
        "type": "text",
        "required": false
      },
      {
        "name": "Value",
        "label": "Value",
        "type": "number",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "PointUpBegin",
        "label": "PointUpBegin",
        "type": "number",
        "required": false
      },
      {
        "name": "PointUpEnd",
        "label": "PointUpEnd",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyVisitUpBegin",
        "label": "QtyVisitUpBegin",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyVisitUpEnd",
        "label": "QtyVisitUpEnd",
        "type": "number",
        "required": false
      },
      {
        "name": "PointKeepBegin",
        "label": "PointKeepBegin",
        "type": "number",
        "required": false
      },
      {
        "name": "PointKeepEnd",
        "label": "PointKeepEnd",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyVisitKeepBegin",
        "label": "QtyVisitKeepBegin",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyVisitKeepEnd",
        "label": "QtyVisitKeepEnd",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyMonth",
        "label": "QtyMonth",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-temp-print-type",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "MstTempPrintType",
    "title": "Danh mục Loại mẫu in (Mst_TempPrintType)",
    "listPath": "/api/mst-temp-print-type/get",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "TempPrintType",
    "filters": [
      {
        "name": "TempPrintType",
        "label": "TempPrintType",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "TempPrintType",
        "label": "Mã loại mẫu in",
        "type": "text",
        "required": true
      },
      {
        "name": "TempPrintName",
        "label": "Tên loại mẫu in",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Mô tả biểu mẫu",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-ward",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstWard",
    "title": "Danh mục Phường/Xã (Mst_Ward)",
    "listPath": "/api/mst-ward/get",
    "listMethod": "GET",
    "createPath": "/api/mst-ward/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-ward/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-ward/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "WardCode",
    "filters": [
      {
        "name": "WardCode",
        "label": "WardCode",
        "type": "text"
      },
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text"
      },
      {
        "name": "DistrictCode",
        "label": "DistrictCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "WardCode",
        "label": "WardCode",
        "type": "text",
        "required": true
      },
      {
        "name": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DistrictCode",
        "label": "DistrictCode",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "WardName",
        "label": "WardName",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "osinos",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "OSInos",
    "title": "Quản trị gói & Tổ chức Inos (OSInos)",
    "listPath": "/api/os-inos/packages",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ParentId",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ParentId",
        "label": "ParentId",
        "type": "number",
        "required": true
      },
      {
        "name": "Name",
        "label": "Name",
        "type": "text",
        "required": false
      },
      {
        "name": "BizType",
        "label": "BizType",
        "type": "text",
        "required": false
      },
      {
        "name": "BizTypeName",
        "label": "BizTypeName",
        "type": "text",
        "required": false
      },
      {
        "name": "BizField",
        "label": "BizField",
        "type": "text",
        "required": false
      },
      {
        "name": "BizFieldName",
        "label": "BizFieldName",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgSize",
        "label": "OrgSize",
        "type": "text",
        "required": false
      },
      {
        "name": "ContactName",
        "label": "ContactName",
        "type": "text",
        "required": false
      },
      {
        "name": "Email",
        "label": "Email",
        "type": "text",
        "required": false
      },
      {
        "name": "PhoneNo",
        "label": "PhoneNo",
        "type": "text",
        "required": false
      },
      {
        "name": "Description",
        "label": "Description",
        "type": "text",
        "required": false
      },
      {
        "name": "Enable",
        "label": "Enable",
        "type": "checkbox",
        "required": false
      }
    ]
  },
  {
    "id": "prm-car-new",
    "group": "4. Khuyến mãi & Voucher",
    "code": "PrmCarNew",
    "title": "Ưu đãi Mua xe Mới (Prm_CarNew)",
    "listPath": "/api/prm-car-new/get",
    "listMethod": "POST",
    "createPath": "/api/prm-car-new/save",
    "createMethod": "POST",
    "updatePath": "/api/prm-car-new/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Prm_CarNew",
    "extraWrap": {
      "Lst_Prm_CarNewDtl": [],
      "Lst_Prm_CarNewSpec": []
    },
    "keyParam": "PRMCNCodeSys",
    "filters": [
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      },
      {
        "name": "PRMCNCodeSys",
        "label": "PRMCNCodeSys",
        "type": "text"
      },
      {
        "name": "PRMCNCode",
        "label": "PRMCNCode",
        "type": "text"
      },
      {
        "name": "PRMCNName",
        "label": "PRMCNName",
        "type": "text"
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PrmCarNewMasterInput",
        "label": "PrmCarNewMasterInput",
        "type": "text",
        "required": true
      },
      {
        "name": "PRMCNCodeSys",
        "label": "PRMCNCodeSys",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text",
        "required": false
      },
      {
        "name": "PRMCNCode",
        "label": "PRMCNCode",
        "type": "text",
        "required": false
      },
      {
        "name": "PRMCNName",
        "label": "PRMCNName",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagAllModel",
        "label": "FlagAllModel",
        "type": "text",
        "required": false
      },
      {
        "name": "PointValAllModel",
        "label": "PointValAllModel",
        "type": "number",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "prm-car-recommend",
    "group": "4. Khuyến mãi & Voucher",
    "code": "PrmCarRecommend",
    "title": "Ưu đãi Giới thiệu Mua xe (Prm_CarRecommend)",
    "listPath": "/api/prm-car-recommend/get",
    "listMethod": "POST",
    "createPath": "/api/prm-car-recommend/save",
    "createMethod": "POST",
    "updatePath": "/api/prm-car-recommend/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Prm_CarRecommend",
    "extraWrap": {
      "Lst_Prm_CarRecommendDtl": [],
      "Lst_Prm_CarRecommendSpec": []
    },
    "keyParam": "PRMCRCodeSys",
    "filters": [
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      },
      {
        "name": "PRMCRCodeSys",
        "label": "PRMCRCodeSys",
        "type": "text"
      },
      {
        "name": "PRMCRCode",
        "label": "PRMCRCode",
        "type": "text"
      },
      {
        "name": "PRMCRName",
        "label": "PRMCRName",
        "type": "text"
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PrmCarRecommendMasterInput",
        "label": "PrmCarRecommendMasterInput",
        "type": "text",
        "required": true
      },
      {
        "name": "PRMCRCodeSys",
        "label": "PRMCRCodeSys",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text",
        "required": false
      },
      {
        "name": "PRMCRCode",
        "label": "PRMCRCode",
        "type": "text",
        "required": false
      },
      {
        "name": "PRMCRName",
        "label": "PRMCRName",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date",
        "required": false
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date",
        "required": false
      },
      {
        "name": "FlagAllModel",
        "label": "FlagAllModel",
        "type": "text",
        "required": false
      },
      {
        "name": "PointValAllModel",
        "label": "PointValAllModel",
        "type": "number",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Remark",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "prm-voucher-new-car",
    "group": "4. Khuyến mãi & Voucher",
    "code": "PrmVoucherNewCar",
    "title": "Chương trình Voucher Xe Mới (Prm_VoucherNewCar)",
    "listPath": "/api/prm-voucher-new-car/get",
    "listMethod": "POST",
    "createPath": "/api/prm-voucher-new-car/save",
    "createMethod": "POST",
    "updatePath": "/api/prm-voucher-new-car/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/prm-voucher-new-car/export",
    "wrapMode": "object",
    "wrapKey": "Prm_VoucherNewCar",
    "extraWrap": {
      "Lst_Prm_VoucherNewCarDtl": [],
      "Lst_Prm_VoucherNewCarSpec": []
    },
    "keyParam": "PrmVoucherCode",
    "filters": [
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      },
      {
        "name": "PrmVoucherCode",
        "label": "PrmVoucherCode",
        "type": "text"
      },
      {
        "name": "PrmVoucherName",
        "label": "PrmVoucherName",
        "type": "text"
      },
      {
        "name": "EffDateStart",
        "label": "EffDateStart",
        "type": "date"
      },
      {
        "name": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "PrmVoucherCode",
        "label": "Mã CT Voucher xe mới",
        "type": "text",
        "required": true
      },
      {
        "name": "PrmVoucherName",
        "label": "Tên chương trình Voucher",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "Mã Tổ chức",
        "type": "text",
        "required": false
      },
      {
        "name": "EffDateStart",
        "label": "Ngày bắt đầu",
        "type": "date",
        "required": true
      },
      {
        "name": "EffDateEnd",
        "label": "Ngày kết thúc",
        "type": "date",
        "required": false
      },
      {
        "name": "ValidityPeriod",
        "label": "Thời hạn hiệu lực (ngày)",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyDayLimitFDlvDate",
        "label": "Số ngày tối đa từ giao xe",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagAllModel",
        "label": "Áp dụng tất cả dòng xe (1/0)",
        "type": "text",
        "required": false
      },
      {
        "name": "PointVoucherAllModel",
        "label": "Điểm Voucher cấp phát",
        "type": "number",
        "required": false
      },
      {
        "name": "PointUseLimitAllModel",
        "label": "Hạn mức tiêu tối đa/RO",
        "type": "number",
        "required": false
      },
      {
        "name": "PrmVoucherStatus",
        "label": "Trạng thái (PENDING/APPROVE/FINISH)",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Ghi chú",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "req-member-register",
    "group": "2. Hội viên & Thẻ (Crd/Req)",
    "code": "ReqMemberRegister",
    "title": "Yêu cầu Đăng ký Hội viên (Req_MemberRegister)",
    "listPath": "/api/req-member-register/get",
    "listMethod": "POST",
    "createPath": "/api/req-member-register/save",
    "createMethod": "POST",
    "updatePath": "/api/req-member-register/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/req-member-register/export",
    "wrapMode": "object",
    "wrapKey": "Req_MemberRegister",
    "extraWrap": {
      "Lst_Req_MemberRegisterIDAttachFile": [],
      "Lst_Req_MemberRegisterVehicleAttachFile": [],
      "Lst_Req_MemberRegisterAttachFile": []
    },
    "keyParam": "ReqMemberRegisterCodeSys",
    "filters": [
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text"
      },
      {
        "name": "ReqMemberRegisterCode",
        "label": "ReqMemberRegisterCode",
        "type": "text"
      },
      {
        "name": "ReqMemberRegisterCodeSys",
        "label": "ReqMemberRegisterCodeSys",
        "type": "text"
      },
      {
        "name": "RegisterDateFrom",
        "label": "RegisterDateFrom",
        "type": "date"
      },
      {
        "name": "RegisterDateTo",
        "label": "RegisterDateTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "ReqMemberRegisterInput",
        "label": "ReqMemberRegisterInput",
        "type": "text",
        "required": true
      },
      {
        "name": "ReqMemberRegisterCodeSys",
        "label": "ReqMemberRegisterCodeSys",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "ReqMemberRegisterCode",
        "label": "ReqMemberRegisterCode",
        "type": "text",
        "required": false
      },
      {
        "name": "ReqMemberRegisterCodeOS",
        "label": "ReqMemberRegisterCodeOS",
        "type": "text",
        "required": false
      },
      {
        "name": "DLCodeRegis",
        "label": "DLCodeRegis",
        "type": "text",
        "required": false
      },
      {
        "name": "RegisterDate",
        "label": "RegisterDate",
        "type": "date",
        "required": false
      },
      {
        "name": "VIN",
        "label": "VIN",
        "type": "text",
        "required": false
      },
      {
        "name": "CarNo",
        "label": "CarNo",
        "type": "text",
        "required": false
      },
      {
        "name": "TradeMarkName",
        "label": "TradeMarkName",
        "type": "text",
        "required": false
      },
      {
        "name": "ModelName",
        "label": "ModelName",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerName",
        "label": "CustomerName",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerPhoneNo",
        "label": "CustomerPhoneNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerDateOfBirth",
        "label": "CustomerDateOfBirth",
        "type": "date",
        "required": false
      },
      {
        "name": "CustomerIDNo",
        "label": "CustomerIDNo",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerEmail",
        "label": "CustomerEmail",
        "type": "text",
        "required": false
      },
      {
        "name": "CustomerAddress",
        "label": "CustomerAddress",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "rpt-master-data",
    "group": "7. Báo cáo & Đối soát (Rpt*)",
    "code": "RptMasterData",
    "title": "Báo cáo tổng hợp MasterData (Rpt_MasterData)",
    "listPath": "/api/rpt-master-data/get",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "PeriodMonth",
    "filters": [
      {
        "name": "DLCode",
        "label": "DLCode",
        "type": "text"
      },
      {
        "name": "DLCPCode",
        "label": "DLCPCode",
        "type": "text"
      },
      {
        "name": "RptDateType",
        "label": "RptDateType",
        "type": "date"
      },
      {
        "name": "RptDateMonth",
        "label": "RptDateMonth",
        "type": "date"
      },
      {
        "name": "RptDateQuarter",
        "label": "RptDateQuarter",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "PeriodMonth",
        "label": "Tháng báo cáo",
        "type": "text",
        "required": true
      },
      {
        "name": "OrgID",
        "label": "Mã Tổ chức",
        "type": "text",
        "required": false
      },
      {
        "name": "QtyRegistrationCardS",
        "label": "Thẻ Bạc ĐK mới",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyRegistrationCardG",
        "label": "Thẻ Vàng ĐK mới",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyRegistrationCardP",
        "label": "Thẻ Bạch kim ĐK mới",
        "type": "number",
        "required": false
      },
      {
        "name": "QtyServiceDMS",
        "label": "Số lượt RO DMS",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountPointInCrease",
        "label": "Giá trị tích điểm (VNĐ)",
        "type": "number",
        "required": false
      },
      {
        "name": "AmountPointUse",
        "label": "Giá trị tiêu điểm (VNĐ)",
        "type": "number",
        "required": false
      },
      {
        "name": "PointConsumption",
        "label": "Điểm tiêu dùng phát sinh",
        "type": "number",
        "required": false
      },
      {
        "name": "PointUse",
        "label": "Tổng điểm đã tiêu",
        "type": "number",
        "required": false
      },
      {
        "name": "PointExpiry",
        "label": "Điểm hết hạn trong kỳ",
        "type": "number",
        "required": false
      }
    ]
  },
  {
    "id": "rpt-period-summary",
    "group": "7. Báo cáo & Đối soát (Rpt*)",
    "code": "RptPeriodSummary",
    "title": "Báo cáo đối soát kỳ (Rpt_PeriodSummary)",
    "listPath": "/api/rpt-period-summary/search",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "/api/rpt-period-summary/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "DLCPCode",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "PeriodMonth",
        "label": "Kỳ đối soát",
        "type": "text",
        "required": true
      },
      {
        "name": "DLCPCode",
        "label": "Mã Đại lý 3S",
        "type": "text",
        "required": true
      },
      {
        "name": "OrgID",
        "label": "Mã Tổ chức",
        "type": "text",
        "required": false
      },
      {
        "name": "ACol",
        "label": "A - Điểm tích tại ĐL (VNĐ)",
        "type": "number",
        "required": false
      },
      {
        "name": "BCol",
        "label": "B - Điểm tiêu tại ĐL (VNĐ)",
        "type": "number",
        "required": false
      },
      {
        "name": "CCol",
        "label": "C - Đặc cách phải nộp",
        "type": "number",
        "required": false
      },
      {
        "name": "DCol",
        "label": "D - Đặc cách được nhận",
        "type": "number",
        "required": false
      },
      {
        "name": "ECol",
        "label": "E - HTV tài trợ",
        "type": "number",
        "required": false
      },
      {
        "name": "FCol",
        "label": "F - ĐL nộp quỹ HTV",
        "type": "number",
        "required": false
      },
      {
        "name": "GCol",
        "label": "G - ĐL nhận bù trừ",
        "type": "number",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Nguồn tính toán",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "sys-access",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "SysAccess",
    "title": "Phân quyền Nhóm - Đối tượng (Sys_Access)",
    "listPath": "/api/sys-access/get",
    "listMethod": "GET",
    "createPath": "/api/sys-access/save",
    "createMethod": "POST",
    "updatePath": "/api/sys-access/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Sys_Access",
    "extraWrap": {},
    "keyParam": "GroupCode",
    "filters": [
      {
        "name": "GroupCode",
        "label": "GroupCode",
        "type": "text"
      },
      {
        "name": "ObjectCode",
        "label": "ObjectCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "GroupCode",
        "label": "Mã nhóm quyền",
        "type": "text",
        "required": true
      },
      {
        "name": "ObjectCode",
        "label": "Mã đối tượng / Menu / Nút",
        "type": "text",
        "required": true
      },
      {
        "name": "so_ObjectName",
        "label": "Tên chức năng",
        "type": "text",
        "required": false
      },
      {
        "name": "so_ObjectType",
        "label": "Loại đối tượng (MENU/BUTTON/FUNC)",
        "type": "text",
        "required": false
      },
      {
        "name": "so_ServiceCode",
        "label": "Phân hệ (LOYALTY/SYS)",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "sys-group",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "SysGroup",
    "title": "Quản lý Nhóm quyền (Sys_Group)",
    "listPath": "/api/sys-group/get",
    "listMethod": "GET",
    "createPath": "/api/sys-group/create",
    "createMethod": "POST",
    "updatePath": "/api/sys-group/update",
    "updateMethod": "POST",
    "deletePath": "/api/sys-group/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "GroupCode",
    "filters": [
      {
        "name": "GroupCode",
        "label": "Mã nhóm quyền",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text"
      },
      {
        "name": "MST",
        "label": "Mã số thuế đơn vị",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "GroupCode",
        "label": "Mã nhóm quyền (GroupCode)",
        "type": "text",
        "required": true
      },
      {
        "name": "GroupName",
        "label": "Tên nhóm quyền hệ thống",
        "type": "text",
        "required": true
      },
      {
        "name": "MST",
        "label": "Mã số thuế đơn vị (MST)",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới (NetworkID)",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "sys-object",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "SysObject",
    "title": "Danh mục Đối tượng phân quyền (Sys_Object)",
    "listPath": "/api/sys-object/get",
    "listMethod": "GET",
    "createPath": "",
    "createMethod": "POST",
    "updatePath": "",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "ObjectCode",
    "filters": [
      {
        "name": "ObjectCode",
        "label": "ObjectCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "ObjectName",
        "label": "ObjectName",
        "type": "text"
      },
      {
        "name": "ServiceCode",
        "label": "ServiceCode",
        "type": "text"
      },
      {
        "name": "ObjectType",
        "label": "ObjectType",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ObjectCode",
        "label": "Mã đối tượng chức năng",
        "type": "text",
        "required": true
      },
      {
        "name": "ObjectName",
        "label": "Tên chức năng / Menu",
        "type": "text",
        "required": true
      },
      {
        "name": "ServiceCode",
        "label": "Mã dịch vụ / Phân hệ",
        "type": "text",
        "required": false
      },
      {
        "name": "ObjectType",
        "label": "Loại đối tượng (MENU/BUTTON/FUNC)",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagExecModal",
        "label": "Mở dạng Modal (1/0)",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "sys-user-in-group",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "SysUserInGroup",
    "title": "Phân nhóm Người dùng (Sys_UserInGroup)",
    "listPath": "/api/sys-user-in-group/get",
    "listMethod": "GET",
    "createPath": "/api/sys-user-in-group/save",
    "createMethod": "POST",
    "updatePath": "/api/sys-user-in-group/save",
    "updateMethod": "POST",
    "deletePath": "",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "list",
    "wrapKey": "Lst_Sys_UserInGroup",
    "extraWrap": {},
    "keyParam": "GroupCode",
    "filters": [
      {
        "name": "GroupCode",
        "label": "GroupCode",
        "type": "text"
      },
      {
        "name": "UserCode",
        "label": "UserCode",
        "type": "text"
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text"
      },
      {
        "name": "MST",
        "label": "MST",
        "type": "text"
      },
      {
        "name": "KeyWord",
        "label": "KeyWord",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "GroupCode",
        "label": "Mã nhóm quyền",
        "type": "text",
        "required": true
      },
      {
        "name": "sg_GroupName",
        "label": "Tên nhóm quyền",
        "type": "text",
        "required": false
      },
      {
        "name": "UserCode",
        "label": "Tài khoản người dùng",
        "type": "text",
        "required": true
      },
      {
        "name": "su_UserName",
        "label": "Họ tên người dùng",
        "type": "text",
        "required": false
      },
      {
        "name": "MST",
        "label": "Mã số thuế đơn vị",
        "type": "text",
        "required": false
      },
      {
        "name": "NetworkID",
        "label": "Mã mạng lưới",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "sys-user",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "SysUser",
    "title": "Quản lý tài khoản hệ thống (Sys_User)",
    "listPath": "/api/sys-user/search",
    "listMethod": "GET",
    "createPath": "/api/sys-user/create",
    "createMethod": "POST",
    "updatePath": "/api/sys-user/update",
    "updateMethod": "PUT",
    "deletePath": "/api/sys-user/delete",
    "deleteMethod": "DELETE",
    "exportPath": "/api/sys-user/export",
    "wrapMode": "flat",
    "wrapKey": "",
    "extraWrap": {},
    "keyParam": "UserCode",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "UserCode",
        "label": "UserCode",
        "type": "text",
        "required": true
      },
      {
        "name": "NetworkID",
        "label": "NetworkID",
        "type": "text",
        "required": false
      },
      {
        "name": "OrgID",
        "label": "OrgID",
        "type": "text",
        "required": false
      },
      {
        "name": "UserName",
        "label": "UserName",
        "type": "text",
        "required": false
      },
      {
        "name": "UserPassword",
        "label": "UserPassword",
        "type": "text",
        "required": false
      },
      {
        "name": "PhoneNo",
        "label": "PhoneNo",
        "type": "text",
        "required": false
      },
      {
        "name": "EMail",
        "label": "EMail",
        "type": "text",
        "required": false
      },
      {
        "name": "MST",
        "label": "MST",
        "type": "text",
        "required": false
      },
      {
        "name": "OrganCode",
        "label": "OrganCode",
        "type": "text",
        "required": false
      },
      {
        "name": "DepartmentCode",
        "label": "DepartmentCode",
        "type": "text",
        "required": false
      },
      {
        "name": "Position",
        "label": "Position",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagDLAdmin",
        "label": "FlagDLAdmin",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagSysAdmin",
        "label": "FlagSysAdmin",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagNNTAdmin",
        "label": "FlagNNTAdmin",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "FlagActive",
        "type": "text",
        "required": false
      },
      {
        "name": "ACAvatar",
        "label": "ACAvatar",
        "type": "text",
        "required": false
      },
      {
        "name": "ACLanguage",
        "label": "ACLanguage",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-gov-tax-id",
    "group": "9. Danh mục Xe & Địa bàn",
    "code": "MstGovTaxID",
    "title": "Cơ quan Thuế quản lý (Mst_GovTaxID)",
    "listPath": "/api/mst-gov-tax-id/get",
    "listMethod": "POST",
    "createPath": "/api/mst-gov-tax-id/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-gov-tax-id/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-gov-tax-id/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_GovTaxID",
    "extraWrap": {},
    "keyParam": "GovTaxID",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      },
      {
        "name": "ProvinceCode",
        "label": "Mã Tỉnh/TP",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "GovTaxID",
        "label": "Mã cơ quan thuế",
        "type": "text",
        "required": true
      },
      {
        "name": "GovTaxName",
        "label": "Tên cơ quan thuế",
        "type": "text",
        "required": true
      },
      {
        "name": "GovTaxIDParent",
        "label": "Mã CQT cấp trên",
        "type": "text",
        "required": false
      },
      {
        "name": "Level",
        "label": "Cấp quản lý",
        "type": "text",
        "required": false
      },
      {
        "name": "ProvinceCode",
        "label": "Mã Tỉnh/TP",
        "type": "text",
        "required": false
      },
      {
        "name": "DistrictCode",
        "label": "Mã Quận/Huyện",
        "type": "text",
        "required": false
      },
      {
        "name": "Address",
        "label": "Địa chỉ trụ sở",
        "type": "text",
        "required": false
      },
      {
        "name": "ContactPhone",
        "label": "Số điện thoại",
        "type": "text",
        "required": false
      },
      {
        "name": "ContactEmail",
        "label": "Email liên hệ",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-inventory-block",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstInventoryBlock",
    "title": "Ô/Khối kho quà tặng (Mst_InventoryBlock)",
    "listPath": "/api/mst-inventory-block/get",
    "listMethod": "POST",
    "createPath": "/api/mst-inventory-block/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-inventory-block/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-inventory-block/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_InventoryBlock",
    "extraWrap": {},
    "keyParam": "InvBlockCode",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      },
      {
        "name": "ShelfCode",
        "label": "Mã kệ kho",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "InvBlockCode",
        "label": "Mã ô/khối kho",
        "type": "text",
        "required": true
      },
      {
        "name": "ShelfCode",
        "label": "Mã kệ kho",
        "type": "text",
        "required": true
      },
      {
        "name": "InvBlockDesc",
        "label": "Mô tả khu vực kho",
        "type": "text",
        "required": false
      },
      {
        "name": "Length",
        "label": "Chiều dài (cm)",
        "type": "number",
        "required": false
      },
      {
        "name": "Width",
        "label": "Chiều rộng (cm)",
        "type": "number",
        "required": false
      },
      {
        "name": "Height",
        "label": "Chiều cao (cm)",
        "type": "number",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Ghi chú lưu kho",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "mst-nnt-type",
    "group": "6. Đại lý, KH & Ánh xạ",
    "code": "MstNNTType",
    "title": "Loại hình Đơn vị / NNT (Mst_NNTType)",
    "listPath": "/api/mst-nnt-type/get",
    "listMethod": "POST",
    "createPath": "/api/mst-nnt-type/create",
    "createMethod": "POST",
    "updatePath": "/api/mst-nnt-type/update",
    "updateMethod": "POST",
    "deletePath": "/api/mst-nnt-type/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Mst_NNTType",
    "extraWrap": {},
    "keyParam": "NNTType",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "NNTType",
        "label": "Mã loại hình NNT",
        "type": "text",
        "required": true
      },
      {
        "name": "NNTTypeName",
        "label": "Tên loại hình Đơn vị / Doanh nghiệp",
        "type": "text",
        "required": true
      },
      {
        "name": "TaxScope",
        "label": "Phạm vi quản lý thuế / đại lý",
        "type": "text",
        "required": false
      },
      {
        "name": "Remark",
        "label": "Ghi chú phân loại nghiệp vụ",
        "type": "text",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUDTimeUTC",
        "label": "Cập nhật cuối UTC",
        "type": "text",
        "required": false
      },
      {
        "name": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "required": false
      }
    ]
  },
  {
    "id": "sys-modules",
    "group": "8. Hệ thống, Phân quyền & Inos",
    "code": "SysModules",
    "title": "Phân hệ Bản quyền Hệ thống (Sys_Modules)",
    "listPath": "/api/sys-modules/get",
    "listMethod": "POST",
    "createPath": "/api/sys-modules/create",
    "createMethod": "POST",
    "updatePath": "/api/sys-modules/update",
    "updateMethod": "POST",
    "deletePath": "/api/sys-modules/delete",
    "deleteMethod": "POST",
    "exportPath": "",
    "wrapMode": "object",
    "wrapKey": "Sys_Modules",
    "extraWrap": {},
    "keyParam": "ModuleCode",
    "filters": [
      {
        "name": "KeyWord",
        "label": "Từ khóa",
        "type": "text"
      },
      {
        "name": "SolutionCode",
        "label": "Mã giải pháp",
        "type": "text"
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "ModuleCode",
        "label": "Mã phân hệ",
        "type": "text",
        "required": true
      },
      {
        "name": "ModuleName",
        "label": "Tên phân hệ bản quyền",
        "type": "text",
        "required": true
      },
      {
        "name": "SolutionCode",
        "label": "Mã giải pháp (LOYALTY/SYS)",
        "type": "text",
        "required": false
      },
      {
        "name": "Description",
        "label": "Mô tả phạm vi chức năng",
        "type": "text",
        "required": false
      },
      {
        "name": "QtyInvoice",
        "label": "Hạn mức chứng từ / GD",
        "type": "number",
        "required": false
      },
      {
        "name": "ValCapacity",
        "label": "Dung lượng lưu trữ (MB)",
        "type": "number",
        "required": false
      },
      {
        "name": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text",
        "required": false
      }
    ]
  }
];
