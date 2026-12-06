// Auto-generated from all 79 *PortController.cs in MiniLoyalty
export const CATALOG_REGISTRY = [
    {
        "id":  "crd-card",
        "group":  "2. Hội viên \u0026 Thẻ (Crd/Req)",
        "code":  "CrdCard",
        "title":  "Thẻ hội viên (Crd_Card)",
        "listPath":  "/api/crd-card/search",
        "listMethod":  "POST",
        "createPath":  "/api/crd-card/create",
        "createMethod":  "POST",
        "updatePath":  "/api/crd-card/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/crd-card/delete",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-card/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "CardNo",
        "filters":  [
                        {
                            "name":  "CrdCardSearchReq",
                            "label":  "CrdCardSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCodeRegis",
                            "label":  "DLCodeRegis",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        },
                        {
                            "name":  "CardSourceCode",
                            "label":  "CardSourceCode",
                            "type":  "text"
                        },
                        {
                            "name":  "VIN",
                            "label":  "VIN",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "CrdCardSaveReq",
                           "label":  "CrdCardSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardNo",
                           "label":  "CardNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardNoPrev",
                           "label":  "CardNoPrev",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ObjectCode",
                           "label":  "ObjectCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MemberNo",
                           "label":  "MemberNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CardSourceCode",
                           "label":  "CardSourceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "RankPolicyCode",
                           "label":  "RankPolicyCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCodeExceptionally",
                           "label":  "DLCodeExceptionally",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PointBonus",
                           "label":  "PointBonus",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointPurchaseAddCar",
                           "label":  "PointPurchaseAddCar",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "EffDateStart",
                           "label":  "EffDateStart",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "EffDateEnd",
                           "label":  "EffDateEnd",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "PointTotal",
                           "label":  "PointTotal",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointBlock",
                           "label":  "PointBlock",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointAvail",
                           "label":  "PointAvail",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "AmountTotal",
                           "label":  "AmountTotal",
                           "type":  "number",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-card-rank",
        "group":  "2. Hội viên \u0026 Thẻ (Crd/Req)",
        "code":  "CrdCardRank",
        "title":  "Xét hạng \u0026 Lịch sử hạng thẻ (Crd_CardRank)",
        "listPath":  "/api/crd-card-rank/search",
        "listMethod":  "POST",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-card-rank/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "CardNo",
        "filters":  [
                        {
                            "name":  "CrdCardRankSearchReq",
                            "label":  "CrdCardRankSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "EffDateEnd",
                            "label":  "EffDateEnd",
                            "type":  "date"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "CardTypeUse",
                            "label":  "CardTypeUse",
                            "type":  "text"
                        },
                        {
                            "name":  "CardNo",
                            "label":  "CardNo",
                            "type":  "text"
                        },
                        {
                            "name":  "CarNo",
                            "label":  "CarNo",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "CrdCardRankItemReq",
                           "label":  "CrdCardRankItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardNo",
                           "label":  "CardNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardTypeUseExpect",
                           "label":  "CardTypeUseExpect",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CardTypeInitExpect",
                           "label":  "CardTypeInitExpect",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-card-transaction-in-crease",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdCardTransactionInCrease",
        "title":  "Giao dịch tích điểm (Crd_CardTransactionInCrease)",
        "listPath":  "/api/crd-card-tx-increase/search",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-card-tx-increase/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "CardTxInCreaseSearchReq",
                            "label":  "CardTxInCreaseSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "AutoId",
                            "label":  "AutoId",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCode",
                            "label":  "DLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ViewerDLCode",
                            "label":  "ViewerDLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "PeriodMonth",
                            "label":  "PeriodMonth",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "crd-card-transaction",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdCardTransaction",
        "title":  "Giao dịch điểm thẻ (Crd_CardTransaction)",
        "listPath":  "/api/crd-card-transaction/search",
        "listMethod":  "POST",
        "createPath":  "/api/crd-card-transaction/create",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-card-transaction/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "TransactionNo",
        "filters":  [
                        {
                            "name":  "CrdCardTxSearchReq",
                            "label":  "CrdCardTxSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "CreateDTimeUTCFrom",
                            "label":  "CreateDTimeUTCFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "CreateDTimeUTCTo",
                            "label":  "CreateDTimeUTCTo",
                            "type":  "date"
                        },
                        {
                            "name":  "EffDateStartFrom",
                            "label":  "EffDateStartFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "EffDateStartTo",
                            "label":  "EffDateStartTo",
                            "type":  "date"
                        },
                        {
                            "name":  "UsePrmDTimeFrom",
                            "label":  "UsePrmDTimeFrom",
                            "type":  "date"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "CrdCardTxCreateReq",
                           "label":  "CrdCardTxCreateReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "TransactionNo",
                           "label":  "TransactionNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardNo",
                           "label":  "CardNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DealPointType",
                           "label":  "DealPointType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AmountChTotal",
                           "label":  "AmountChTotal",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointRef",
                           "label":  "PointRef",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyVisitChTotal",
                           "label":  "QtyVisitChTotal",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyPrChTotal",
                           "label":  "QtyPrChTotal",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PrProgramCode",
                           "label":  "PrProgramCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCode",
                           "label":  "DLCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-card-transaction-service-turn",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdCardTransactionServiceTurn",
        "title":  "Giao dịch lượt dịch vụ (Crd_CardTransactionServiceTurn)",
        "listPath":  "/api/crd-card-tx-serviceturn/search",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-card-tx-serviceturn/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "ServiceTurnSearchReq",
                            "label":  "ServiceTurnSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCode",
                            "label":  "DLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "RefNo",
                            "label":  "RefNo",
                            "type":  "text"
                        },
                        {
                            "name":  "CreateDTimeFrom",
                            "label":  "CreateDTimeFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "CreateDTimeTo",
                            "label":  "CreateDTimeTo",
                            "type":  "date"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "crd-deal-ser-ro",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdDealSerRO",
        "title":  "Giao dịch báo giá dịch vụ RO (Crd_DealSerRO)",
        "listPath":  "/api/crd-deal-ser-ro/search",
        "listMethod":  "GET",
        "createPath":  "/api/crd-deal-ser-ro/add",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DealSerRONo",
        "filters":  [
                        {
                            "name":  "DealSerRoSearchReq",
                            "label":  "DealSerRoSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DealSerRONo",
                            "label":  "DealSerRONo",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "CardNo",
                            "label":  "CardNo",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCode",
                            "label":  "DLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "DealSerROStatus",
                            "label":  "DealSerROStatus",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "DealSerRoActionReq",
                           "label":  "DealSerRoActionReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DealSerRONo",
                           "label":  "DealSerRONo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DLCode",
                           "label":  "DLCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MemberNo",
                           "label":  "MemberNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CardNo",
                           "label":  "CardNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CarNo",
                           "label":  "CarNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "VIN",
                           "label":  "VIN",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AmountUse",
                           "label":  "AmountUse",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointTotal",
                           "label":  "PointTotal",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointRankTotal",
                           "label":  "PointRankTotal",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointVoucher",
                           "label":  "PointVoucher",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointActualVoucher",
                           "label":  "PointActualVoucher",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "TotalDiscount",
                           "label":  "TotalDiscount",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagOnlyPoint",
                           "label":  "FlagOnlyPoint",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagNoServiceTurn",
                           "label":  "FlagNoServiceTurn",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "UserCode",
                           "label":  "UserCode",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-deal-use-promotion",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "CrdDealUsePromotion",
        "title":  "Sử dụng ưu đãi (Crd_DealUsePromotion)",
        "listPath":  "/api/crd-deal-use-promotion/search",
        "listMethod":  "GET",
        "createPath":  "/api/crd-deal-use-promotion/save",
        "createMethod":  "POST",
        "updatePath":  "/api/crd-deal-use-promotion/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DealUsePrmNo",
        "filters":  [
                        {
                            "name":  "DealPromoSearchReq",
                            "label":  "DealPromoSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DealCode",
                            "label":  "DealCode",
                            "type":  "text"
                        },
                        {
                            "name":  "CardNo",
                            "label":  "CardNo",
                            "type":  "text"
                        },
                        {
                            "name":  "IDCardNo",
                            "label":  "IDCardNo",
                            "type":  "text"
                        },
                        {
                            "name":  "UsePrmDTimeFrom",
                            "label":  "UsePrmDTimeFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "UsePrmDTimeTo",
                            "label":  "UsePrmDTimeTo",
                            "type":  "date"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "DealPromoSaveReq",
                           "label":  "DealPromoSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DealUsePrmNo",
                           "label":  "DealUsePrmNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DLCPCode",
                           "label":  "DLCPCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "UsePrmDTime",
                           "label":  "UsePrmDTime",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CardNo",
                           "label":  "CardNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CardType",
                           "label":  "CardType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-member-change-info",
        "group":  "2. Hội viên \u0026 Thẻ (Crd/Req)",
        "code":  "CrdMemberChangeInfo",
        "title":  "Yêu cầu đổi thông tin hội viên (Crd_MemberChangeInfo)",
        "listPath":  "/api/crd-member-change-info/search",
        "listMethod":  "GET",
        "createPath":  "/api/crd-member-change-info/save",
        "createMethod":  "POST",
        "updatePath":  "/api/crd-member-change-info/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/crd-member-change-info/delete",
        "deleteMethod":  "DELETE",
        "exportPath":  "/api/crd-member-change-info/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "RequestNo",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MemberChangeInfoSaveReq",
                           "label":  "MemberChangeInfoSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "RequestNo",
                           "label":  "RequestNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "MemberNo",
                           "label":  "MemberNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCodeRequest",
                           "label":  "DLCodeRequest",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "RequestType",
                           "label":  "RequestType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "RemarkHTV",
                           "label":  "RemarkHTV",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AttachFilePath",
                           "label":  "AttachFilePath",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AttachFileName",
                           "label":  "AttachFileName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AttachFileSize",
                           "label":  "AttachFileSize",
                           "type":  "number",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-member-column-change",
        "group":  "2. Hội viên \u0026 Thẻ (Crd/Req)",
        "code":  "CrdMemberColumnChange",
        "title":  "Danh mục cột thay đổi hội viên (Crd_MemberColumnChange)",
        "listPath":  "/api/crd-member-column-change/search",
        "listMethod":  "GET",
        "createPath":  "/api/crd-member-column-change/save",
        "createMethod":  "POST",
        "updatePath":  "/api/crd-member-column-change/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/crd-member-column-change/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ColumnCode",
        "filters":  [
                        {
                            "name":  "MemberColumnChangeSearchReq",
                            "label":  "MemberColumnChangeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ColumnCode",
                            "label":  "ColumnCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ColumnName",
                            "label":  "ColumnName",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagLinkMst",
                            "label":  "FlagLinkMst",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MemberColumnChangeSaveReq",
                           "label":  "MemberColumnChangeSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ColumnCode",
                           "label":  "ColumnCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ColumnName",
                           "label":  "ColumnName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagLinkMst",
                           "label":  "FlagLinkMst",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MasterName",
                           "label":  "MasterName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-member-discount-transaction",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdMemberDiscountTransaction",
        "title":  "Giao dịch chiết khấu hội viên (Crd_MemberDiscountTransaction)",
        "listPath":  "/api/crd-member-discount-tx/search",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-member-discount-tx/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "DiscountTxSearchReq",
                            "label":  "DiscountTxSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCode",
                            "label":  "DLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "RefNo",
                            "label":  "RefNo",
                            "type":  "text"
                        },
                        {
                            "name":  "CardTypeApply",
                            "label":  "CardTypeApply",
                            "type":  "text"
                        },
                        {
                            "name":  "CreateDateFrom",
                            "label":  "CreateDateFrom",
                            "type":  "date"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "crd-member-perform-add-point",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdMemberPerformAddPoint",
        "title":  "Thực hiện tích điểm mua xe (Crd_MemberPerformAddPoint)",
        "listPath":  "/api/crd-member-perform-addpoint/list",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "crd-member-perform-birhday",
        "group":  "3. Giao dịch \u0026 Tích điểm",
        "code":  "CrdMemberPerformBirhday",
        "title":  "Tặng điểm \u0026 Voucher sinh nhật (Crd_MemberPerformBirhday)",
        "listPath":  "/api/crd-member-perform-birthday/list",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "crd-member",
        "group":  "2. Hội viên \u0026 Thẻ (Crd/Req)",
        "code":  "CrdMember",
        "title":  "Hội viên Loyalty (Crd_Member)",
        "listPath":  "/api/crd-member/search",
        "listMethod":  "POST",
        "createPath":  "/api/crd-member/save",
        "createMethod":  "POST",
        "updatePath":  "/api/crd-member/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/crd-member/delete",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-member/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "MemberNo",
        "filters":  [
                        {
                            "name":  "CrdMemberSearchReq",
                            "label":  "CrdMemberSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "RegistrationDateFrom",
                            "label":  "RegistrationDateFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "RegistrationDateTo",
                            "label":  "RegistrationDateTo",
                            "type":  "date"
                        },
                        {
                            "name":  "MemberActiveDateFrom",
                            "label":  "MemberActiveDateFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "MemberActiveDateTo",
                            "label":  "MemberActiveDateTo",
                            "type":  "date"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "CrdMemberSaveReq",
                           "label":  "CrdMemberSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "MemberNo",
                           "label":  "MemberNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OldMemberNo",
                           "label":  "OldMemberNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCodeRegis",
                           "label":  "DLCodeRegis",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCodeExceptionally",
                           "label":  "DLCodeExceptionally",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "RegistrationDate",
                           "label":  "RegistrationDate",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "CustomerCode",
                           "label":  "CustomerCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ProvinceCode",
                           "label":  "ProvinceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DistrictCode",
                           "label":  "DistrictCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "UserCode_Member",
                           "label":  "UserCode_Member",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MemberName",
                           "label":  "MemberName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MemberGender",
                           "label":  "MemberGender",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "IDCardNo",
                           "label":  "IDCardNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PhoneNo",
                           "label":  "PhoneNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DateOfBirth",
                           "label":  "DateOfBirth",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "MemAddress",
                           "label":  "MemAddress",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "crd-member-voucher",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "CrdMemberVoucher",
        "title":  "Voucher hội viên (Crd_MemberVoucher)",
        "listPath":  "/api/crd-member-voucher/list",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "/api/crd-member-voucher/update",
        "updateMethod":  "PUT",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-member-voucher-tx/export-rpt",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MemberVoucherGetReq",
                            "label":  "MemberVoucherGetReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "crd-member-voucher-transaction",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "CrdMemberVoucherTransaction",
        "title":  "Giao dịch Voucher hội viên (Crd_MemberVoucherTransaction)",
        "listPath":  "/api/crd-member-voucher-transaction/search",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/crd-member-voucher-transaction/export-rpt",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "customer-dynamic-field",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "CustomerDynamicField",
        "title":  "Cấu hình trường động khách hàng (Customer_DynamicField)",
        "listPath":  "/api/customer-dynamic-field/get",
        "listMethod":  "GET",
        "createPath":  "/api/customer-dynamic-field/save",
        "createMethod":  "POST",
        "updatePath":  "/api/customer-dynamic-field/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Customer_DynamicField",
        "extraWrap":  {
                          "Lst_Customer_DynamicField":  [

                                                        ]
                      },
        "keyParam":  "CustomerDynamicFieldItemReq",
        "filters":  [
                        {
                            "name":  "CustomerDynamicFieldSearchReq",
                            "label":  "CustomerDynamicFieldSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "CustomerDynamicFieldItemReq",
                           "label":  "CustomerDynamicFieldItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Detail",
                           "label":  "Detail",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "inv-ftemp-print",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "InvFTempPrint",
        "title":  "Danh mục mẫu in chứng từ (InvF_TempPrint)",
        "listPath":  "/api/invf-temp-print/get",
        "listMethod":  "GET",
        "createPath":  "/api/invf-temp-print/save",
        "createMethod":  "POST",
        "updatePath":  "/api/invf-temp-print/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/invf-temp-print/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "IF_TempPrintNo",
        "filters":  [
                        {
                            "name":  "InvFTempPrintSearchReq",
                            "label":  "InvFTempPrintSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "IF_TempPrintNo",
                            "label":  "IF_TempPrintNo",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "TempPrintType",
                            "label":  "TempPrintType",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "InvFTempPrintSaveReq",
                           "label":  "InvFTempPrintSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "IF_TempPrintNo",
                           "label":  "IF_TempPrintNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "TempPrintType",
                           "label":  "TempPrintType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "IF_TempPrintName",
                           "label":  "IF_TempPrintName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "LogoFilePath",
                           "label":  "LogoFilePath",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BackgroundFilePath",
                           "label":  "BackgroundFilePath",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "TempPrintBody",
                           "label":  "TempPrintBody",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTName",
                           "label":  "NNTName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTAddress",
                           "label":  "NNTAddress",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTPhone",
                           "label":  "NNTPhone",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTFax",
                           "label":  "NNTFax",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTEmail",
                           "label":  "NNTEmail",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTWebsite",
                           "label":  "NNTWebsite",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTBankName",
                           "label":  "NNTBankName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTAccNo",
                           "label":  "NNTAccNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "map-dealer-cporg",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MapDealerCPOrg",
        "title":  "Ánh xạ Đại lý - Tổ chức (Map_DealerCP_Org)",
        "listPath":  "/api/map-dealer-cp-org/get",
        "listMethod":  "GET",
        "createPath":  "/api/map-dealer-cp-org/save",
        "createMethod":  "POST",
        "updatePath":  "/api/map-dealer-cp-org/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/map-dealer-cp-org/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DLCPCode",
        "filters":  [
                        {
                            "name":  "MapDealerCpOrgGetReq",
                            "label":  "MapDealerCpOrgGetReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MapDealerCpOrgEntryReq",
                           "label":  "MapDealerCpOrgEntryReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DLCPCode",
                           "label":  "DLCPCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "map-dealer-discount",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MapDealerDiscount",
        "title":  "Ánh xạ Đại lý - Mã chiết khấu (Map_DealerDiscount)",
        "listPath":  "/api/map-dealer-discount/get",
        "listMethod":  "GET",
        "createPath":  "/api/map-dealer-discount/save",
        "createMethod":  "POST",
        "updatePath":  "/api/map-dealer-discount/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/map-dealer-discount/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DLCode",
        "filters":  [
                        {
                            "name":  "MapDealerDiscountSearchReq",
                            "label":  "MapDealerDiscountSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCode",
                            "label":  "DLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "DiscountCode",
                            "label":  "DiscountCode",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MapDealerDiscountSaveReq",
                           "label":  "MapDealerDiscountSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DLCode",
                           "label":  "DLCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DiscountCode",
                           "label":  "DiscountCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "map-query-dealer-member",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MapQueryDealerMember",
        "title":  "Đại lý truy vấn hội viên (Map_QueryDealer_Member)",
        "listPath":  "/api/map-query-dealer-member/get",
        "listMethod":  "GET",
        "createPath":  "/api/map-query-dealer-member/create",
        "createMethod":  "POST",
        "updatePath":  "/api/map-query-dealer-member/save",
        "updateMethod":  "PUT",
        "deletePath":  "/api/map-query-dealer-member/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DLCPCode",
        "filters":  [
                        {
                            "name":  "MapQueryDealerMemberGetReq",
                            "label":  "MapQueryDealerMemberGetReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        },
                        {
                            "name":  "MemberNo",
                            "label":  "MemberNo",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MapQueryDealerMemberCreateReq",
                           "label":  "MapQueryDealerMemberCreateReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DLCPCode",
                           "label":  "DLCPCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "MemberNo",
                           "label":  "MemberNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "QueryDate",
                           "label":  "QueryDate",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "PhoneNo",
                           "label":  "PhoneNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Map_QueryDealer_Member",
                           "label":  "Map_QueryDealer_Member",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "map-user-in-notify-type",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MapUserInNotifyType",
        "title":  "Phân quyền nhận thông báo (Map_UserInNotifyType)",
        "listPath":  "/api/map-user-in-notify-type/get",
        "listMethod":  "GET",
        "createPath":  "/api/map-user-in-notify-type/save",
        "createMethod":  "POST",
        "updatePath":  "/api/map-user-in-notify-type/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-manage-notify/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "UserCode",
        "filters":  [
                        {
                            "name":  "MapUserInNotifyTypeGetReq",
                            "label":  "MapUserInNotifyTypeGetReq",
                            "type":  "text"
                        },
                        {
                            "name":  "UserCode",
                            "label":  "UserCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NotifyType",
                            "label":  "NotifyType",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagNotify",
                            "label":  "FlagNotify",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MapUserInNotifyTypeItemReq",
                           "label":  "MapUserInNotifyTypeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "UserCode",
                           "label":  "UserCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NotifyType",
                           "label":  "NotifyType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagNotify",
                           "label":  "FlagNotify",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-agent",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstAgent",
        "title":  "Danh mục Đại lý/Agent (Mst_Agent)",
        "listPath":  "/api/mst-agent/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-agent/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-agent/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-agent/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstAgentSearchReq",
                            "label":  "MstAgentSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "AgentCode",
                            "label":  "AgentCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ProvinceCode",
                            "label":  "ProvinceCode",
                            "type":  "text"
                        },
                        {
                            "name":  "DistrictCode",
                            "label":  "DistrictCode",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-area",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstArea",
        "title":  "Danh mục Khu vực (Mst_Area)",
        "listPath":  "/api/mst-area/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-area/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-area/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Mst_Area",
        "extraWrap":  {
                          "Lst_Mst_Area":  [

                                           ]
                      },
        "keyParam":  "AreaCode",
        "filters":  [
                        {
                            "name":  "MstAreaSearchReq",
                            "label":  "MstAreaSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "AreaCode",
                            "label":  "AreaCode",
                            "type":  "text"
                        },
                        {
                            "name":  "AreaCodeParent",
                            "label":  "AreaCodeParent",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstAreaItemReq",
                           "label":  "MstAreaItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AreaCode",
                           "label":  "AreaCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AreaCodeParent",
                           "label":  "AreaCodeParent",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AreaName",
                           "label":  "AreaName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AreaDesc",
                           "label":  "AreaDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-birth-policy",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstBirthPolicy",
        "title":  "Chính sách Sinh nhật (Mst_BirthPolicy)",
        "listPath":  "/api/mst-birth-policy/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-birth-policy/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-birth-policy/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-birth-policy/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Mst_BirthPolicy",
        "extraWrap":  {
                          "Lst_Mst_BirthPolicyDtl":  [

                                                     ]
                      },
        "keyParam":  "BirthPolicyNo",
        "filters":  [
                        {
                            "name":  "MstBirthPolicySearchReq",
                            "label":  "MstBirthPolicySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "BirthPolicyNo",
                            "label":  "BirthPolicyNo",
                            "type":  "text"
                        },
                        {
                            "name":  "ParamPrType",
                            "label":  "ParamPrType",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagPoint",
                            "label":  "FlagPoint",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagVoucher",
                            "label":  "FlagVoucher",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstBirthPolicyInputReq",
                           "label":  "MstBirthPolicyInputReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "BirthPolicyNo",
                           "label":  "BirthPolicyNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ParamPrType",
                           "label":  "ParamPrType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BirthPolicyName",
                           "label":  "BirthPolicyName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "EffDateStart",
                           "label":  "EffDateStart",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "EffDateEnd",
                           "label":  "EffDateEnd",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagPoint",
                           "label":  "FlagPoint",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagVoucher",
                           "label":  "FlagVoucher",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-car-brand",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstCarBrand",
        "title":  "Danh mục Nhãn hiệu xe (Mst_CarBrand)",
        "listPath":  "/api/mst-car-brand/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-car-brand/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-car-brand/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-car-brand/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "BrandCode",
        "filters":  [
                        {
                            "name":  "MstCarBrandSearchReq",
                            "label":  "MstCarBrandSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "BrandCode",
                            "label":  "BrandCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCarBrandItemReq",
                           "label":  "MstCarBrandItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "BrandCode",
                           "label":  "BrandCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BrandName",
                           "label":  "BrandName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-card-type",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstCardType",
        "title":  "Danh mục Hạng thẻ (Mst_CardType)",
        "listPath":  "/api/mst-card-type/get",
        "listMethod":  "POST",
        "createPath":  "/api/mst-card-type/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-card-type/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-card-type/delete",
        "deleteMethod":  "POST",
        "exportPath":  "/api/mst-card-type/export",
        "wrapMode":  "object",
        "wrapKey":  "Mst_CardType",
        "extraWrap":  {

                      },
        "keyParam":  "CardType",
        "filters":  [
                        {
                            "name":  "MstCardTypeSearchReq",
                            "label":  "MstCardTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "CardType",
                            "label":  "CardType",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCardTypeItemReq",
                           "label":  "MstCardTypeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardType",
                           "label":  "CardType",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CardTypeName",
                           "label":  "CardTypeName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Value",
                           "label":  "Value",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-car-model",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstCarModel",
        "title":  "Danh mục Dòng xe (Mst_CarModel)",
        "listPath":  "/api/mst-car-model/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-car-model/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-car-model/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-car-model/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ModelCode",
        "filters":  [
                        {
                            "name":  "MstCarModelSearchReq",
                            "label":  "MstCarModelSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ModelCode",
                            "label":  "ModelCode",
                            "type":  "text"
                        },
                        {
                            "name":  "BrandCode",
                            "label":  "BrandCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCarModelItemReq",
                           "label":  "MstCarModelItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ModelCode",
                           "label":  "ModelCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BrandCode",
                           "label":  "BrandCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ModelName",
                           "label":  "ModelName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-certificate-group",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstCertificateGroup",
        "title":  "Danh mục Nhóm chứng chỉ (Mst_CertificateGroup)",
        "listPath":  "/api/mst-certificate-group/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-certificate-group/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-certificate-group/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Mst_CertificateGroup",
        "extraWrap":  {

                      },
        "keyParam":  "CertificateGroupCode",
        "filters":  [
                        {
                            "name":  "MstCertificateGroupSearchReq",
                            "label":  "MstCertificateGroupSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "CertificateGroupCode",
                            "label":  "CertificateGroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCertificateGroupSaveReq",
                           "label":  "MstCertificateGroupSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CertificateGroupCode",
                           "label":  "CertificateGroupCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CertificateGroupName",
                           "label":  "CertificateGroupName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Mst_CertificateGroup",
                           "label":  "Mst_CertificateGroup",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-column-config",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "MstColumnConfig",
        "title":  "Cấu hình Cột hiển thị (Mst_ColumnConfig)",
        "listPath":  "/api/mst-column-config/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-column-config/update",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ColumnConfigGrpCode",
        "filters":  [
                        {
                            "name":  "MstColumnConfigSearchReq",
                            "label":  "MstColumnConfigSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "ColumnConfigGrpCode",
                            "label":  "ColumnConfigGrpCode",
                            "type":  "text"
                        },
                        {
                            "name":  "TableName",
                            "label":  "TableName",
                            "type":  "text"
                        },
                        {
                            "name":  "ColumnName",
                            "label":  "ColumnName",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstColumnConfigItemReq",
                           "label":  "MstColumnConfigItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ColumnConfigGrpCode",
                           "label":  "ColumnConfigGrpCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "TableName",
                           "label":  "TableName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ColumnName",
                           "label":  "ColumnName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ColumnFormat",
                           "label":  "ColumnFormat",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ColumnDesc",
                           "label":  "ColumnDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-country",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstCountry",
        "title":  "Danh mục Quốc gia (Mst_Country)",
        "listPath":  "/api/mst-country/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-country/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-country/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-country/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "CountryCode",
        "filters":  [
                        {
                            "name":  "MstCountrySearchReq",
                            "label":  "MstCountrySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "CountryCode",
                            "label":  "CountryCode",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCountryItemReq",
                           "label":  "MstCountryItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CountryCode",
                           "label":  "CountryCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CountryName",
                           "label":  "CountryName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-customer-group",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstCustomerGroup",
        "title":  "Danh mục Nhóm khách hàng (Mst_CustomerGroup)",
        "listPath":  "/api/mst-customer-group/get",
        "listMethod":  "POST",
        "createPath":  "/api/mst-customer-group/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-customer-group/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-customer-group/delete",
        "deleteMethod":  "POST",
        "exportPath":  "/api/mst-customer-group/export",
        "wrapMode":  "object",
        "wrapKey":  "Mst_CustomerGroup",
        "extraWrap":  {
                          "Lst_Mst_CustomerGroup":  [

                                                    ],
                          "Lst_Mst_CustomerGroupImages":  [

                                                          ]
                      },
        "keyParam":  "CustomerGrpCode",
        "filters":  [
                        {
                            "name":  "MstCustomerGroupSearchReq",
                            "label":  "MstCustomerGroupSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerGrpCode",
                            "label":  "CustomerGrpCode",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerGrpCodeParent",
                            "label":  "CustomerGrpCodeParent",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerGrpName",
                            "label":  "CustomerGrpName",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCustomerGroupItemReq",
                           "label":  "MstCustomerGroupItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerGrpCode",
                           "label":  "CustomerGrpCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerGrpCodeParent",
                           "label":  "CustomerGrpCodeParent",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerGrpName",
                           "label":  "CustomerGrpName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerGrpDesc",
                           "label":  "CustomerGrpDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-customer-in-area",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstCustomerInArea",
        "title":  "Khách hàng theo Khu vực (Mst_CustomerInArea)",
        "listPath":  "/api/mst-customer-in-area/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-customer-in-area/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-customer-in-area/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "MstCustomerInAreaSaveReq",
        "filters":  [
                        {
                            "name":  "MstCustomerInAreaGetReq",
                            "label":  "MstCustomerInAreaGetReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerCodeSys",
                            "label":  "CustomerCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "AreaCode",
                            "label":  "AreaCode",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCustomerInAreaSaveReq",
                           "label":  "MstCustomerInAreaSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-customer-in-customer-group",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstCustomerInCustomerGroup",
        "title":  "Khách hàng trong Nhóm KH (Mst_CustomerInCustomerGroup)",
        "listPath":  "/api/mst-customer-in-customer-group/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-customer-in-customer-group/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-customer-in-customer-group/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "MstCustomerInCustomerGroupSaveReq",
        "filters":  [
                        {
                            "name":  "MstCustomerInCustomerGroupGetReq",
                            "label":  "MstCustomerInCustomerGroupGetReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerGrpCode",
                            "label":  "CustomerGrpCode",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerCodeSys",
                            "label":  "CustomerCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCustomerInCustomerGroupSaveReq",
                           "label":  "MstCustomerInCustomerGroupSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-customer",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstCustomer",
        "title":  "Danh mục Khách hàng (Mst_Customer)",
        "listPath":  "/api/mst-customer/get",
        "listMethod":  "POST",
        "createPath":  "/api/mst-customer/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-customer/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-customer/delete",
        "deleteMethod":  "POST",
        "exportPath":  "/api/mst-customer/export",
        "wrapMode":  "object",
        "wrapKey":  "Mst_Customer",
        "extraWrap":  {
                          "Lst_Mst_Customer":  [

                                               ],
                          "Lst_Mst_CustomerInCustomerGroup":  [

                                                              ],
                          "Lst_UserOwner_Customer":  [

                                                     ],
                          "Lst_Mst_CustomerInArea":  [

                                                     ],
                          "Lst_Customer_InCustomer":  [

                                                      ]
                      },
        "keyParam":  "CustomerCodeSys",
        "filters":  [
                        {
                            "name":  "MstCustomerSearchReq",
                            "label":  "MstCustomerSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerCodeSys",
                            "label":  "CustomerCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerCode",
                            "label":  "CustomerCode",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerName",
                            "label":  "CustomerName",
                            "type":  "text"
                        },
                        {
                            "name":  "CustomerPhone",
                            "label":  "CustomerPhone",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstCustomerItemReq",
                           "label":  "MstCustomerItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerCodeSys",
                           "label":  "CustomerCodeSys",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerCode",
                           "label":  "CustomerCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerType",
                           "label":  "CustomerType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerGrpCode",
                           "label":  "CustomerGrpCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerSourceCode",
                           "label":  "CustomerSourceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerName",
                           "label":  "CustomerName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerNameEN",
                           "label":  "CustomerNameEN",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerGender",
                           "label":  "CustomerGender",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerPhoneNo",
                           "label":  "CustomerPhoneNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerMobilePhone",
                           "label":  "CustomerMobilePhone",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ProvinceCode",
                           "label":  "ProvinceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DistrictCode",
                           "label":  "DistrictCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "WardCode",
                           "label":  "WardCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AreaCode",
                           "label":  "AreaCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerAvatarName",
                           "label":  "CustomerAvatarName",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-dealer-cp",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstDealerCP",
        "title":  "Danh mục Đại lý (Mst_DealerCP)",
        "listPath":  "/api/mst-dealercp/get",
        "listMethod":  "POST",
        "createPath":  "/api/mst-dealercp/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-dealercp/update",
        "updateMethod":  "PUT",
        "deletePath":  "/api/mst-dealercp/delete",
        "deleteMethod":  "DELETE",
        "exportPath":  "/api/mst-dealercp/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DLCPCode",
        "filters":  [
                        {
                            "name":  "MstDealerCpSearchReq",
                            "label":  "MstDealerCpSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MapDealerCpOrgItemReq",
                           "label":  "MapDealerCpOrgItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DLCPCode",
                           "label":  "DLCPCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-department",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstDepartment",
        "title":  "Danh mục Phòng ban (Mst_Department)",
        "listPath":  "/api/mst-department/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-department/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-department/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-department/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DepartmentCode",
        "filters":  [
                        {
                            "name":  "MstDepartmentSearchReq",
                            "label":  "MstDepartmentSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DepartmentCode",
                            "label":  "DepartmentCode",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "DepartmentCodeParent",
                            "label":  "DepartmentCodeParent",
                            "type":  "text"
                        },
                        {
                            "name":  "MST",
                            "label":  "MST",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstDepartmentItemReq",
                           "label":  "MstDepartmentItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DepartmentCode",
                           "label":  "DepartmentCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentCodeParent",
                           "label":  "DepartmentCodeParent",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentBUCode",
                           "label":  "DepartmentBUCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentBUPattern",
                           "label":  "DepartmentBUPattern",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentLevel",
                           "label":  "DepartmentLevel",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "MST",
                           "label":  "MST",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentName",
                           "label":  "DepartmentName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentDesc",
                           "label":  "DepartmentDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-discipline",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstDiscipline",
        "title":  "Danh mục Hình thức kỷ luật (Mst_Discipline)",
        "listPath":  "/api/mst-discipline/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-discipline/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-discipline/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-discipline/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DisciplineCode",
        "filters":  [
                        {
                            "name":  "MstDisciplineSearchReq",
                            "label":  "MstDisciplineSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DisciplineCode",
                            "label":  "DisciplineCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstDisciplineItemReq",
                           "label":  "MstDisciplineItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DisciplineCode",
                           "label":  "DisciplineCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DisciplineName",
                           "label":  "DisciplineName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DisciplineDesc",
                           "label":  "DisciplineDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-district",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstDistrict",
        "title":  "Danh mục Quận/Huyện (Mst_District)",
        "listPath":  "/api/mst-district/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-district/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-district/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-district/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "DistrictCode",
        "filters":  [
                        {
                            "name":  "MstDistrictSearchReq",
                            "label":  "MstDistrictSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ProvinceCode",
                            "label":  "ProvinceCode",
                            "type":  "text"
                        },
                        {
                            "name":  "DistrictCode",
                            "label":  "DistrictCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstDistrictItemReq",
                           "label":  "MstDistrictItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "DistrictCode",
                           "label":  "DistrictCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ProvinceCode",
                           "label":  "ProvinceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DistrictName",
                           "label":  "DistrictName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-ethnic-category",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstEthnicCategory",
        "title":  "Danh mục Dân tộc (Mst_EthnicCategory)",
        "listPath":  "/api/mst-ethnic-category/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstEthnicCategorySearchReq",
                            "label":  "MstEthnicCategorySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "EthnicCode",
                            "label":  "EthnicCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-expense-type",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstExpenseType",
        "title":  "Danh mục Đối tượng Thanh toán (Mst_ExpenseType)",
        "listPath":  "/api/mst-expense-type/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-expense-type/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-expense-type/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-expense-type/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ExpenseType",
        "filters":  [
                        {
                            "name":  "MstExpenseTypeSearchReq",
                            "label":  "MstExpenseTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ExpenseType",
                            "label":  "ExpenseType",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstExpenseTypeItemReq",
                           "label":  "MstExpenseTypeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ExpenseType",
                           "label":  "ExpenseType",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ExpenseTypeName",
                           "label":  "ExpenseTypeName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-family-status",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstFamilyStatus",
        "title":  "Danh mục Thành phần gia đình (Mst_FamilyStatus)",
        "listPath":  "/api/mst-family-status/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstFamilyStatusSearchReq",
                            "label":  "MstFamilyStatusSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "FamilyStatusCode",
                            "label":  "FamilyStatusCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-gender",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstGender",
        "title":  "Danh mục Giới tính (Mst_Gender)",
        "listPath":  "/api/mst-gender/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstGenderSearchReq",
                            "label":  "MstGenderSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "GenderCode",
                            "label":  "GenderCode",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-gov-idtype",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstGovIDType",
        "title":  "Loại giấy tờ tùy thân (Mst_GovIDType)",
        "listPath":  "/api/mst-gov-id-type/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-gov-id-type/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-gov-id-type/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-gov-id-type/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "GovIDType",
        "filters":  [
                        {
                            "name":  "MstGovIDTypeSearchReq",
                            "label":  "MstGovIDTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "GovIDType",
                            "label":  "GovIDType",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstGovIDTypeItemReq",
                           "label":  "MstGovIDTypeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "GovIDType",
                           "label":  "GovIDType",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "GovIDTypeName",
                           "label":  "GovIDTypeName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-grade",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstGrade",
        "title":  "Danh mục Trình độ / Ngạch bậc (Mst_Grade)",
        "listPath":  "/api/mst-grade/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-grade/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-grade/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-grade/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "GradeCode",
        "filters":  [
                        {
                            "name":  "MstGradeSearchReq",
                            "label":  "MstGradeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "GradeCode",
                            "label":  "GradeCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstGradeItemReq",
                           "label":  "MstGradeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "GradeCode",
                           "label":  "GradeCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "GradeName",
                           "label":  "GradeName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "GradeDesc",
                           "label":  "GradeDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-leave-day",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstLeaveDay",
        "title":  "Danh mục Ngày nghỉ phép (Mst_LeaveDay)",
        "listPath":  "/api/mst-leave-day/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-leave-day/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-leave-day/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-leave-day/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "LeaveDayCodeSys",
        "filters":  [
                        {
                            "name":  "MstLeaveDaySearchReq",
                            "label":  "MstLeaveDaySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "LeaveDayCodeSys",
                            "label":  "LeaveDayCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstLeaveDayItemReq",
                           "label":  "MstLeaveDayItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "LeaveDayCodeSys",
                           "label":  "LeaveDayCodeSys",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NormalLeaveDay",
                           "label":  "NormalLeaveDay",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "MinDevotedYear",
                           "label":  "MinDevotedYear",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "LeaveDaySpecial",
                           "label":  "LeaveDaySpecial",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "LeaveDayJob",
                           "label":  "LeaveDayJob",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-leave-type",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstLeaveType",
        "title":  "Danh mục Loại nghỉ phép (Mst_LeaveType)",
        "listPath":  "/api/mst-leave-type/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-leave-type/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-leave-type/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-leave-type/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "LeaveTypeCode",
        "filters":  [
                        {
                            "name":  "MstLeaveTypeSearchReq",
                            "label":  "MstLeaveTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "LeaveTypeCode",
                            "label":  "LeaveTypeCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagUnPaid",
                            "label":  "FlagUnPaid",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagInsurance",
                            "label":  "FlagInsurance",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstLeaveTypeItemReq",
                           "label":  "MstLeaveTypeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "LeaveTypeCode",
                           "label":  "LeaveTypeCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "LeaveType",
                           "label":  "LeaveType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "LeaveTypeDesc",
                           "label":  "LeaveTypeDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagUnPaid",
                           "label":  "FlagUnPaid",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagInsurance",
                           "label":  "FlagInsurance",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-major-group",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstMajorGroup",
        "title":  "Danh mục Nhóm chuyên môn (Mst_MajorGroup)",
        "listPath":  "/api/mst-major-group/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-major-group/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-major-group/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-major-group/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "MajorGroupCode",
        "filters":  [
                        {
                            "name":  "MstMajorGroupSearchReq",
                            "label":  "MstMajorGroupSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MajorGroupCode",
                            "label":  "MajorGroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstMajorGroupItemReq",
                           "label":  "MstMajorGroupItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "MajorGroupCode",
                           "label":  "MajorGroupCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MajorGroupName",
                           "label":  "MajorGroupName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MajorGroupDesc",
                           "label":  "MajorGroupDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-major",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstMajor",
        "title":  "Danh mục Chuyên ngành (Mst_Major)",
        "listPath":  "/api/mst-major/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-major/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-major/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-major/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "MajorCode",
        "filters":  [
                        {
                            "name":  "MstMajorSearchReq",
                            "label":  "MstMajorSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MajorCode",
                            "label":  "MajorCode",
                            "type":  "text"
                        },
                        {
                            "name":  "MajorGroupCode",
                            "label":  "MajorGroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstMajorItemReq",
                           "label":  "MstMajorItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "MajorCode",
                           "label":  "MajorCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MajorName",
                           "label":  "MajorName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MajorDesc",
                           "label":  "MajorDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MajorGroupCode",
                           "label":  "MajorGroupCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-nnt",
        "group":  "6. Đại lý, KH \u0026 Ánh xạ",
        "code":  "MstNnt",
        "title":  "Danh mục Doanh nghiệp / Đại lý (Mst_NNT)",
        "listPath":  "/api/mst-nnt/get",
        "listMethod":  "POST",
        "createPath":  "/api/mst-nnt/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-nnt/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-nnt/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "MST",
        "filters":  [
                        {
                            "name":  "MstNntSearchReq",
                            "label":  "MstNntSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "MST",
                            "label":  "MST",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        },
                        {
                            "name":  "NNTFullName",
                            "label":  "NNTFullName",
                            "type":  "text"
                        },
                        {
                            "name":  "MSTParent",
                            "label":  "MSTParent",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstNntSaveReq",
                           "label":  "MstNntSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "MST",
                           "label":  "MST",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTFullName",
                           "label":  "NNTFullName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTShortName",
                           "label":  "NNTShortName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MSTParent",
                           "label":  "MSTParent",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ProvinceCode",
                           "label":  "ProvinceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DistrictCode",
                           "label":  "DistrictCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCode",
                           "label":  "DLCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTAddress",
                           "label":  "NNTAddress",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTMobile",
                           "label":  "NNTMobile",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTPhone",
                           "label":  "NNTPhone",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTFax",
                           "label":  "NNTFax",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PresentBy",
                           "label":  "PresentBy",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BusinessRegNo",
                           "label":  "BusinessRegNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NNTPosition",
                           "label":  "NNTPosition",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PresentIDNo",
                           "label":  "PresentIDNo",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-org",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "MstOrg",
        "title":  "Danh mục Tổ chức (Mst_Org)",
        "listPath":  "/api/mst-org/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-org/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-org/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-org/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "OrgBUCode",
        "filters":  [
                        {
                            "name":  "MstOrgSearchReq",
                            "label":  "MstOrgSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgParent",
                            "label":  "OrgParent",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "MST",
                            "label":  "MST",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstOrgItemReq",
                           "label":  "MstOrgItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgParent",
                           "label":  "OrgParent",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgBUCode",
                           "label":  "OrgBUCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgBUPattern",
                           "label":  "OrgBUPattern",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgLevel",
                           "label":  "OrgLevel",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "MST",
                           "label":  "MST",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-param-promotion",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstParamPromotion",
        "title":  "Tham số Chương trình Ưu đãi (Mst_ParamPromotion)",
        "listPath":  "/api/mst-param-promotion/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-param-promotion/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-param-promotion/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "PrProgramCode",
        "filters":  [
                        {
                            "name":  "MstParamPromotionSearchReq",
                            "label":  "MstParamPromotionSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "PrProgramCode",
                            "label":  "PrProgramCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ParamPrType",
                            "label":  "ParamPrType",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstParamPromotionItemReq",
                           "label":  "MstParamPromotionItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "PrProgramCode",
                           "label":  "PrProgramCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ParamPrType",
                           "label":  "ParamPrType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PrProgramName",
                           "label":  "PrProgramName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "QtyDateBefore",
                           "label":  "QtyDateBefore",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyDateAfter",
                           "label":  "QtyDateAfter",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-param-sys",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstParamSys",
        "title":  "Tham số Hệ thống (Mst_ParamSys)",
        "listPath":  "/api/mst-param-sys/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-param-sys/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-param-sys/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ParamCode",
        "filters":  [
                        {
                            "name":  "MstParamSysSearchReq",
                            "label":  "MstParamSysSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ParamCode",
                            "label":  "ParamCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstParamSysItemReq",
                           "label":  "MstParamSysItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ParamCode",
                           "label":  "ParamCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ParamValue",
                           "label":  "ParamValue",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-personal-background",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstPersonalBackground",
        "title":  "Danh mục Thành phần bản thân (Mst_PersonalBackground)",
        "listPath":  "/api/mst-personal-background/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstPersonalBackgroundSearchReq",
                            "label":  "MstPersonalBackgroundSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "PersonalBGCode",
                            "label":  "PersonalBGCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-policy-expense-type",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstPolicyExpenseType",
        "title":  "Chính sách Đối tượng Thanh toán (Mst_PolicyExpenseType)",
        "listPath":  "/api/mst-policy-expense-type/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-policy-expense-type/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-policy-expense-type/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "PolicyExpenseTypeNo",
        "filters":  [
                        {
                            "name":  "MstPolicyExpenseTypeSearchReq",
                            "label":  "MstPolicyExpenseTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "PolicyExpenseTypeNo",
                            "label":  "PolicyExpenseTypeNo",
                            "type":  "text"
                        },
                        {
                            "name":  "ExpenseType",
                            "label":  "ExpenseType",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstPolicyExpenseTypeItemReq",
                           "label":  "MstPolicyExpenseTypeItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "PolicyExpenseTypeNo",
                           "label":  "PolicyExpenseTypeNo",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ExpenseType",
                           "label":  "ExpenseType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ExpenseTypeNameActual",
                           "label":  "ExpenseTypeNameActual",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ExpenseTypeName",
                           "label":  "ExpenseTypeName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagPoint",
                           "label":  "FlagPoint",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "AmountRate",
                           "label":  "AmountRate",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "MaxRankReviewPoint",
                           "label":  "MaxRankReviewPoint",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "MaxAccumulationPoint",
                           "label":  "MaxAccumulationPoint",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagCountService",
                           "label":  "FlagCountService",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagPointRank",
                           "label":  "FlagPointRank",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagDiscount",
                           "label":  "FlagDiscount",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DiscountRate",
                           "label":  "DiscountRate",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-policy-money-to-point-service",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstPolicyMoneyToPointService",
        "title":  "Chính sách Quy đổi Tiền → Điểm DV (Mst_PolicyMoneyToPointService)",
        "listPath":  "/api/mst-policy-money-to-point-service/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-policy-money-to-point-service/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-policy-money-to-point-service/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Mst_PolicyMoneyToPointService",
        "extraWrap":  {
                          "Lst_Mst_PolicyMoneyToPointServiceDtl":  [

                                                                   ]
                      },
        "keyParam":  "PolicyCode",
        "filters":  [
                        {
                            "name":  "MstPolicyMoneySearchReq",
                            "label":  "MstPolicyMoneySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "PolicyCode",
                            "label":  "PolicyCode",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstPolicyMoneyHeaderReq",
                           "label":  "MstPolicyMoneyHeaderReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "PolicyCode",
                           "label":  "PolicyCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "EffDateStart",
                           "label":  "EffDateStart",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "EffDateEnd",
                           "label":  "EffDateEnd",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-position",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstPosition",
        "title":  "Danh mục Chức danh (Mst_Position)",
        "listPath":  "/api/mst-position/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-position/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-position/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-position/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "PositionCode",
        "filters":  [
                        {
                            "name":  "MstPositionSearchReq",
                            "label":  "MstPositionSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "PositionCode",
                            "label":  "PositionCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstPositionItemReq",
                           "label":  "MstPositionItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PositionCode",
                           "label":  "PositionCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PositionName",
                           "label":  "PositionName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PositionDesc",
                           "label":  "PositionDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-promotion-program",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "MstPromotionProgram",
        "title":  "Chương trình Ưu đãi (Mst_PromotionProgram)",
        "listPath":  "/api/mst-promotion-program/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-promotion-program/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-promotion-program/save",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-promotion-program/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Mst_PromotionProgram",
        "extraWrap":  {
                          "Lst_Mst_PromotionProgramDtl":  [

                                                          ],
                          "Lst_Mst_PromotionProgramSpec":  [

                                                           ]
                      },
        "keyParam":  "PrProgramCode",
        "filters":  [
                        {
                            "name":  "MstPromotionProgramSearchReq",
                            "label":  "MstPromotionProgramSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "PrProgramCode",
                            "label":  "PrProgramCode",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagAllDL",
                            "label":  "FlagAllDL",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstPromotionProgramItemReq",
                           "label":  "MstPromotionProgramItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "PrProgramCode",
                           "label":  "PrProgramCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PrProgramName",
                           "label":  "PrProgramName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "EffDateStart",
                           "label":  "EffDateStart",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "EffDateEnd",
                           "label":  "EffDateEnd",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ListDealer",
                           "label":  "ListDealer",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagAllDL",
                           "label":  "FlagAllDL",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-province",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstProvince",
        "title":  "Danh mục Tỉnh/Thành phố (Mst_Province)",
        "listPath":  "/api/mst-province/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-province/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-province/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-province/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ProvinceCode",
        "filters":  [
                        {
                            "name":  "MstProvinceSearchReq",
                            "label":  "MstProvinceSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ProvinceCode",
                            "label":  "ProvinceCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstProvinceItemReq",
                           "label":  "MstProvinceItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ProvinceCode",
                           "label":  "ProvinceCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ProvinceName",
                           "label":  "ProvinceName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-purchase-type",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstPurchaseType",
        "title":  "Danh mục Loại hình mua xe (Mst_PurchaseType)",
        "listPath":  "/api/mst-purchase-type/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstPurchaseTypeSearchReq",
                            "label":  "MstPurchaseTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "PurchaseType",
                            "label":  "PurchaseType",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-qualification-form",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstQualificationForm",
        "title":  "Danh mục Hình thức đào tạo (Mst_QualificationForm)",
        "listPath":  "/api/mst-qualification-form/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstQualificationFormSearchReq",
                            "label":  "MstQualificationFormSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "QualificationFormCode",
                            "label":  "QualificationFormCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-qualification",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstQualification",
        "title":  "Danh mục Trình độ học vấn (Mst_Qualification)",
        "listPath":  "/api/mst-qualification/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-qualification/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-qualification/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-qualification/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "QualificationCode",
        "filters":  [
                        {
                            "name":  "MstQualificationSearchReq",
                            "label":  "MstQualificationSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "QualificationCode",
                            "label":  "QualificationCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstQualificationItemReq",
                           "label":  "MstQualificationItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "QualificationCode",
                           "label":  "QualificationCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "QualificationName",
                           "label":  "QualificationName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-rank-policy",
        "group":  "5. Chính sách \u0026 Tham số",
        "code":  "MstRankPolicy",
        "title":  "Chính sách Xếp hạng Thẻ (Mst_RankPolicy)",
        "listPath":  "/api/mst-rank-policy/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-rank-policy/save",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-rank-policy/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "CardType",
        "filters":  [
                        {
                            "name":  "MstRankPolicySearchReq",
                            "label":  "MstRankPolicySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "CardType",
                            "label":  "CardType",
                            "type":  "text"
                        },
                        {
                            "name":  "RankPolicyCode",
                            "label":  "RankPolicyCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstRankPolicyItemReq",
                           "label":  "MstRankPolicyItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "CardType",
                           "label":  "CardType",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "RankPolicyCode",
                           "label":  "RankPolicyCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Value",
                           "label":  "Value",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PointUpBegin",
                           "label":  "PointUpBegin",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointUpEnd",
                           "label":  "PointUpEnd",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyVisitUpBegin",
                           "label":  "QtyVisitUpBegin",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyVisitUpEnd",
                           "label":  "QtyVisitUpEnd",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointKeepBegin",
                           "label":  "PointKeepBegin",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "PointKeepEnd",
                           "label":  "PointKeepEnd",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyVisitKeepBegin",
                           "label":  "QtyVisitKeepBegin",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyVisitKeepEnd",
                           "label":  "QtyVisitKeepEnd",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "QtyMonth",
                           "label":  "QtyMonth",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-religion-category",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstReligionCategory",
        "title":  "Danh mục Tôn giáo (Mst_ReligionCategory)",
        "listPath":  "/api/mst-religion-category/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstReligionCategorySearchReq",
                            "label":  "MstReligionCategorySearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ReligionCode",
                            "label":  "ReligionCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-resign-reason",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstResignReason",
        "title":  "Danh mục Lý do nghỉ việc (Mst_ResignReason)",
        "listPath":  "/api/mst-resign-reason/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-resign-reason/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-resign-reason/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-resign-reason/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ReasonID",
        "filters":  [
                        {
                            "name":  "MstResignReasonSearchReq",
                            "label":  "MstResignReasonSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "ReasonID",
                            "label":  "ReasonID",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstResignReasonItemReq",
                           "label":  "MstResignReasonItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ReasonID",
                           "label":  "ReasonID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ResignReason",
                           "label":  "ResignReason",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ReasonDesc",
                           "label":  "ReasonDesc",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "mst-skill-group",
        "group":  "10. Danh mục HRM \u0026 Mở rộng",
        "code":  "MstSkillGroup",
        "title":  "Danh mục Nhóm kỹ năng (Mst_SkillGroup)",
        "listPath":  "/api/mst-skill-group/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstSkillGroupSearchReq",
                            "label":  "MstSkillGroupSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "SkillGroupCode",
                            "label":  "SkillGroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-temp-print-type",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "MstTempPrintType",
        "title":  "Danh mục Loại mẫu in (Mst_TempPrintType)",
        "listPath":  "/api/mst-temp-print-type/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "MstTempPrintTypeSearchReq",
                            "label":  "MstTempPrintTypeSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "TempPrintType",
                            "label":  "TempPrintType",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "mst-ward",
        "group":  "9. Danh mục Xe \u0026 Địa bàn",
        "code":  "MstWard",
        "title":  "Danh mục Phường/Xã (Mst_Ward)",
        "listPath":  "/api/mst-ward/get",
        "listMethod":  "GET",
        "createPath":  "/api/mst-ward/create",
        "createMethod":  "POST",
        "updatePath":  "/api/mst-ward/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/mst-ward/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "WardCode",
        "filters":  [
                        {
                            "name":  "MstWardSearchReq",
                            "label":  "MstWardSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "WardCode",
                            "label":  "WardCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ProvinceCode",
                            "label":  "ProvinceCode",
                            "type":  "text"
                        },
                        {
                            "name":  "DistrictCode",
                            "label":  "DistrictCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "MstWardItemReq",
                           "label":  "MstWardItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "WardCode",
                           "label":  "WardCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ProvinceCode",
                           "label":  "ProvinceCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DistrictCode",
                           "label":  "DistrictCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "WardName",
                           "label":  "WardName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "osinos",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "OSInos",
        "title":  "Quản trị gói \u0026 Tổ chức Inos (OSInos)",
        "listPath":  "/api/os-inos/packages",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "ParentId",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "OsInosOrgCreateReq",
                           "label":  "OsInosOrgCreateReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ParentId",
                           "label":  "ParentId",
                           "type":  "number",
                           "required":  true
                       },
                       {
                           "name":  "Name",
                           "label":  "Name",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BizType",
                           "label":  "BizType",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BizTypeName",
                           "label":  "BizTypeName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BizField",
                           "label":  "BizField",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "BizFieldName",
                           "label":  "BizFieldName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgSize",
                           "label":  "OrgSize",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ContactName",
                           "label":  "ContactName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Email",
                           "label":  "Email",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PhoneNo",
                           "label":  "PhoneNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Description",
                           "label":  "Description",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Enable",
                           "label":  "Enable",
                           "type":  "checkbox",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "prm-car-new",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "PrmCarNew",
        "title":  "Ưu đãi Mua xe Mới (Prm_CarNew)",
        "listPath":  "/api/prm-car-new/get",
        "listMethod":  "POST",
        "createPath":  "/api/prm-car-new/save",
        "createMethod":  "POST",
        "updatePath":  "/api/prm-car-new/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Prm_CarNew",
        "extraWrap":  {
                          "Lst_Prm_CarNewDtl":  [

                                                ],
                          "Lst_Prm_CarNewSpec":  [

                                                 ]
                      },
        "keyParam":  "PRMCNCodeSys",
        "filters":  [
                        {
                            "name":  "PrmCarNewSearchReq",
                            "label":  "PrmCarNewSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        },
                        {
                            "name":  "PRMCNCodeSys",
                            "label":  "PRMCNCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "PRMCNCode",
                            "label":  "PRMCNCode",
                            "type":  "text"
                        },
                        {
                            "name":  "PRMCNName",
                            "label":  "PRMCNName",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "PrmCarNewMasterInput",
                           "label":  "PrmCarNewMasterInput",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "PRMCNCodeSys",
                           "label":  "PRMCNCodeSys",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCPCode",
                           "label":  "DLCPCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PRMCNCode",
                           "label":  "PRMCNCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PRMCNName",
                           "label":  "PRMCNName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "EffDateStart",
                           "label":  "EffDateStart",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "EffDateEnd",
                           "label":  "EffDateEnd",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "FlagAllModel",
                           "label":  "FlagAllModel",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PointValAllModel",
                           "label":  "PointValAllModel",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "prm-car-recommend",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "PrmCarRecommend",
        "title":  "Ưu đãi Giới thiệu Mua xe (Prm_CarRecommend)",
        "listPath":  "/api/prm-car-recommend/get",
        "listMethod":  "POST",
        "createPath":  "/api/prm-car-recommend/save",
        "createMethod":  "POST",
        "updatePath":  "/api/prm-car-recommend/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "object",
        "wrapKey":  "Prm_CarRecommend",
        "extraWrap":  {
                          "Lst_Prm_CarRecommendDtl":  [

                                                      ],
                          "Lst_Prm_CarRecommendSpec":  [

                                                       ]
                      },
        "keyParam":  "PRMCRCodeSys",
        "filters":  [
                        {
                            "name":  "PrmCarRecommendSearchReq",
                            "label":  "PrmCarRecommendSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        },
                        {
                            "name":  "PRMCRCodeSys",
                            "label":  "PRMCRCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "PRMCRCode",
                            "label":  "PRMCRCode",
                            "type":  "text"
                        },
                        {
                            "name":  "PRMCRName",
                            "label":  "PRMCRName",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "PrmCarRecommendMasterInput",
                           "label":  "PrmCarRecommendMasterInput",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "PRMCRCodeSys",
                           "label":  "PRMCRCodeSys",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCPCode",
                           "label":  "DLCPCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PRMCRCode",
                           "label":  "PRMCRCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PRMCRName",
                           "label":  "PRMCRName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "EffDateStart",
                           "label":  "EffDateStart",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "EffDateEnd",
                           "label":  "EffDateEnd",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "FlagAllModel",
                           "label":  "FlagAllModel",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PointValAllModel",
                           "label":  "PointValAllModel",
                           "type":  "number",
                           "required":  false
                       },
                       {
                           "name":  "Remark",
                           "label":  "Remark",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "prm-voucher-new-car",
        "group":  "4. Khuyến mãi \u0026 Voucher",
        "code":  "PrmVoucherNewCar",
        "title":  "Chương trình Voucher Xe Mới (Prm_VoucherNewCar)",
        "listPath":  "/api/prm-voucher-new-car/get",
        "listMethod":  "POST",
        "createPath":  "/api/prm-voucher-new-car/save",
        "createMethod":  "POST",
        "updatePath":  "/api/prm-voucher-new-car/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/prm-voucher-new-car/export",
        "wrapMode":  "object",
        "wrapKey":  "Prm_VoucherNewCar",
        "extraWrap":  {
                          "Lst_Prm_VoucherNewCarDtl":  [

                                                       ],
                          "Lst_Prm_VoucherNewCarSpec":  [

                                                        ]
                      },
        "keyParam":  "PrmVoucherNewCarSaveReq",
        "filters":  [
                        {
                            "name":  "PrmVoucherNewCarSearchReq",
                            "label":  "PrmVoucherNewCarSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        },
                        {
                            "name":  "PrmVoucherCode",
                            "label":  "PrmVoucherCode",
                            "type":  "text"
                        },
                        {
                            "name":  "PrmVoucherName",
                            "label":  "PrmVoucherName",
                            "type":  "text"
                        },
                        {
                            "name":  "EffDateStart",
                            "label":  "EffDateStart",
                            "type":  "date"
                        },
                        {
                            "name":  "EffDateEnd",
                            "label":  "EffDateEnd",
                            "type":  "date"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "PrmVoucherNewCarSaveReq",
                           "label":  "PrmVoucherNewCarSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "Prm_VoucherNewCar",
                           "label":  "Prm_VoucherNewCar",
                           "type":  "text",
                           "required":  true
                       }
                   ]
    },
    {
        "id":  "req-member-register",
        "group":  "2. Hội viên \u0026 Thẻ (Crd/Req)",
        "code":  "ReqMemberRegister",
        "title":  "Yêu cầu Đăng ký Hội viên (Req_MemberRegister)",
        "listPath":  "/api/req-member-register/get",
        "listMethod":  "POST",
        "createPath":  "/api/req-member-register/save",
        "createMethod":  "POST",
        "updatePath":  "/api/req-member-register/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/req-member-register/export",
        "wrapMode":  "object",
        "wrapKey":  "Req_MemberRegister",
        "extraWrap":  {
                          "Lst_Req_MemberRegisterIDAttachFile":  [

                                                                 ],
                          "Lst_Req_MemberRegisterVehicleAttachFile":  [

                                                                      ],
                          "Lst_Req_MemberRegisterAttachFile":  [

                                                               ]
                      },
        "keyParam":  "ReqMemberRegisterCodeSys",
        "filters":  [
                        {
                            "name":  "ReqMemberRegisterSearchReq",
                            "label":  "ReqMemberRegisterSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "OrgID",
                            "label":  "OrgID",
                            "type":  "text"
                        },
                        {
                            "name":  "ReqMemberRegisterCode",
                            "label":  "ReqMemberRegisterCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ReqMemberRegisterCodeSys",
                            "label":  "ReqMemberRegisterCodeSys",
                            "type":  "text"
                        },
                        {
                            "name":  "RegisterDateFrom",
                            "label":  "RegisterDateFrom",
                            "type":  "date"
                        },
                        {
                            "name":  "RegisterDateTo",
                            "label":  "RegisterDateTo",
                            "type":  "date"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "ReqMemberRegisterInput",
                           "label":  "ReqMemberRegisterInput",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ReqMemberRegisterCodeSys",
                           "label":  "ReqMemberRegisterCodeSys",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ReqMemberRegisterCode",
                           "label":  "ReqMemberRegisterCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ReqMemberRegisterCodeOS",
                           "label":  "ReqMemberRegisterCodeOS",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DLCodeRegis",
                           "label":  "DLCodeRegis",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "RegisterDate",
                           "label":  "RegisterDate",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "VIN",
                           "label":  "VIN",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CarNo",
                           "label":  "CarNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "TradeMarkName",
                           "label":  "TradeMarkName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ModelName",
                           "label":  "ModelName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerName",
                           "label":  "CustomerName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerPhoneNo",
                           "label":  "CustomerPhoneNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerDateOfBirth",
                           "label":  "CustomerDateOfBirth",
                           "type":  "date",
                           "required":  false
                       },
                       {
                           "name":  "CustomerIDNo",
                           "label":  "CustomerIDNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerEmail",
                           "label":  "CustomerEmail",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "CustomerAddress",
                           "label":  "CustomerAddress",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "rpt-master-data",
        "group":  "7. Báo cáo \u0026 Đối soát (Rpt*)",
        "code":  "RptMasterData",
        "title":  "Báo cáo tổng hợp MasterData (Rpt_MasterData)",
        "listPath":  "/api/rpt-master-data/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "RptMasterDataSearchReq",
                            "label":  "RptMasterDataSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCode",
                            "label":  "DLCode",
                            "type":  "text"
                        },
                        {
                            "name":  "DLCPCode",
                            "label":  "DLCPCode",
                            "type":  "text"
                        },
                        {
                            "name":  "RptDateType",
                            "label":  "RptDateType",
                            "type":  "date"
                        },
                        {
                            "name":  "RptDateMonth",
                            "label":  "RptDateMonth",
                            "type":  "date"
                        },
                        {
                            "name":  "RptDateQuarter",
                            "label":  "RptDateQuarter",
                            "type":  "date"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "rpt-period-summary",
        "group":  "7. Báo cáo \u0026 Đối soát (Rpt*)",
        "code":  "RptPeriodSummary",
        "title":  "Báo cáo đối soát kỳ (Rpt_PeriodSummary)",
        "listPath":  "/api/rpt-period-summary/search",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "/api/rpt-period-summary/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "sys-access",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "SysAccess",
        "title":  "Phân quyền Nhóm - Đối tượng (Sys_Access)",
        "listPath":  "/api/sys-access/get",
        "listMethod":  "GET",
        "createPath":  "/api/sys-access/save",
        "createMethod":  "POST",
        "updatePath":  "/api/sys-access/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "GroupCode",
        "filters":  [
                        {
                            "name":  "SysAccessSearchReq",
                            "label":  "SysAccessSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "GroupCode",
                            "label":  "GroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ObjectCode",
                            "label":  "ObjectCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "SysAccessItemReq",
                           "label":  "SysAccessItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "GroupCode",
                           "label":  "GroupCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "ObjectCode",
                           "label":  "ObjectCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "so_ObjectType",
                           "label":  "so_ObjectType",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "sys-group",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "SysGroup",
        "title":  "Quản lý Nhóm quyền (Sys_Group)",
        "listPath":  "/api/sys-group/get",
        "listMethod":  "GET",
        "createPath":  "/api/sys-group/create",
        "createMethod":  "POST",
        "updatePath":  "/api/sys-group/update",
        "updateMethod":  "POST",
        "deletePath":  "/api/sys-group/delete",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "GroupCode",
        "filters":  [
                        {
                            "name":  "SysGroupSearchReq",
                            "label":  "SysGroupSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "GroupCode",
                            "label":  "GroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "MST",
                            "label":  "MST",
                            "type":  "text"
                        },
                        {
                            "name":  "FlagActive",
                            "label":  "FlagActive",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "SysGroupItemReq",
                           "label":  "SysGroupItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "GroupCode",
                           "label":  "GroupCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MST",
                           "label":  "MST",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "GroupName",
                           "label":  "GroupName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "sys-object",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "SysObject",
        "title":  "Danh mục Đối tượng phân quyền (Sys_Object)",
        "listPath":  "/api/sys-object/get",
        "listMethod":  "GET",
        "createPath":  "",
        "createMethod":  "POST",
        "updatePath":  "",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "id",
        "filters":  [
                        {
                            "name":  "SysObjectSearchReq",
                            "label":  "SysObjectSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "ObjectCode",
                            "label":  "ObjectCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "ObjectName",
                            "label":  "ObjectName",
                            "type":  "text"
                        },
                        {
                            "name":  "ServiceCode",
                            "label":  "ServiceCode",
                            "type":  "text"
                        },
                        {
                            "name":  "ObjectType",
                            "label":  "ObjectType",
                            "type":  "text"
                        }
                    ],
        "fields":  [

                   ]
    },
    {
        "id":  "sys-user-in-group",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "SysUserInGroup",
        "title":  "Phân nhóm Người dùng (Sys_UserInGroup)",
        "listPath":  "/api/sys-user-in-group/get",
        "listMethod":  "GET",
        "createPath":  "/api/sys-user-in-group/save",
        "createMethod":  "POST",
        "updatePath":  "/api/sys-user-in-group/save",
        "updateMethod":  "POST",
        "deletePath":  "",
        "deleteMethod":  "POST",
        "exportPath":  "",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "GroupCode",
        "filters":  [
                        {
                            "name":  "SysUserInGroupSearchReq",
                            "label":  "SysUserInGroupSearchReq",
                            "type":  "text"
                        },
                        {
                            "name":  "GroupCode",
                            "label":  "GroupCode",
                            "type":  "text"
                        },
                        {
                            "name":  "UserCode",
                            "label":  "UserCode",
                            "type":  "text"
                        },
                        {
                            "name":  "NetworkID",
                            "label":  "NetworkID",
                            "type":  "text"
                        },
                        {
                            "name":  "MST",
                            "label":  "MST",
                            "type":  "text"
                        },
                        {
                            "name":  "KeyWord",
                            "label":  "KeyWord",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "SysUserInGroupItemReq",
                           "label":  "SysUserInGroupItemReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "GroupCode",
                           "label":  "GroupCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "UserCode",
                           "label":  "UserCode",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    },
    {
        "id":  "sys-user",
        "group":  "8. Hệ thống, Phân quyền \u0026 Inos",
        "code":  "SysUser",
        "title":  "Quản lý tài khoản hệ thống (Sys_User)",
        "listPath":  "/api/sys-user/search",
        "listMethod":  "GET",
        "createPath":  "/api/sys-user/create",
        "createMethod":  "POST",
        "updatePath":  "/api/sys-user/update",
        "updateMethod":  "PUT",
        "deletePath":  "/api/sys-user/delete",
        "deleteMethod":  "DELETE",
        "exportPath":  "/api/sys-user/export",
        "wrapMode":  "flat",
        "wrapKey":  "",
        "extraWrap":  {

                      },
        "keyParam":  "UserCode",
        "filters":  [
                        {
                            "name":  "KeyWord",
                            "label":  "Từ khóa",
                            "type":  "text"
                        }
                    ],
        "fields":  [
                       {
                           "name":  "SysUserSaveReq",
                           "label":  "SysUserSaveReq",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "UserCode",
                           "label":  "UserCode",
                           "type":  "text",
                           "required":  true
                       },
                       {
                           "name":  "NetworkID",
                           "label":  "NetworkID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrgID",
                           "label":  "OrgID",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "UserName",
                           "label":  "UserName",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "UserPassword",
                           "label":  "UserPassword",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "PhoneNo",
                           "label":  "PhoneNo",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "EMail",
                           "label":  "EMail",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "MST",
                           "label":  "MST",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "OrganCode",
                           "label":  "OrganCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "DepartmentCode",
                           "label":  "DepartmentCode",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "Position",
                           "label":  "Position",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagDLAdmin",
                           "label":  "FlagDLAdmin",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagSysAdmin",
                           "label":  "FlagSysAdmin",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagNNTAdmin",
                           "label":  "FlagNNTAdmin",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "FlagActive",
                           "label":  "FlagActive",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ACAvatar",
                           "label":  "ACAvatar",
                           "type":  "text",
                           "required":  false
                       },
                       {
                           "name":  "ACLanguage",
                           "label":  "ACLanguage",
                           "type":  "text",
                           "required":  false
                       }
                   ]
    }
]
