USE [Gamgee1903]
GO

/****** Object:  StoredProcedure [dbo].[WaitlistSnapshot]    Script Date: 5/7/2019 2:50:19 PM ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[WaitlistSnapshot] @wl_org varchar(2), @wl_date datetime
as

/*drop temp tables*/
if object_id('tempdb.dbo.#wlreg') is not null drop table #wlreg
if object_id('tempdb.dbo.#px_demo') is not null drop table #px_demo
if object_id('tempdb.dbo.#waitlistcenter1809') is not null drop table #waitlistcenter1809
if object_id('tempdb.dbo.#institution') is not null drop table #institution
if object_id('tempdb.dbo.#Institution_Providers') is not null drop table #Institution_Providers
if object_id('tempdb.dbo.#providers') is not null drop table #providers
if object_id('tempdb.dbo.#LAS_current') is not null drop table #LAS_current
if object_id('tempdb.dbo.#pediatric_lung_priority') is not null drop table #pediatric_lung_priority
if object_id('tempdb.dbo.#inactive_stat') is not null drop table #inactive_stat
if object_id('tempdb.dbo.#inactive_stat_all') is not null drop table #inactive_stat_all
if object_id('tempdb.dbo.#max_titer_type_date1') is not null drop table #max_titer_type_date1
if object_id('tempdb.dbo.#max_titer_type_date2') is not null drop table #max_titer_type_date2
if object_id('tempdb.dbo.#wlreg_titer_thor') is not null drop table #wlreg_titer_thor
if object_id('tempdb.dbo.#LAS_exception_approved') is not null drop table #LAS_exception_approved
if object_id('tempdb.dbo.#lung_priority_recent') is not null drop table #lung_priority_recent
if object_id('tempdb.dbo.#priority_waiting_time') is not null drop table #priority_waiting_time

/*create temp tables from audit tables*/
select wl_id
, wlreg_audit_id
, px_id
, wl_org
, listing_ctr_cd
, listing_ctr_ty
, listing_dt
, doncrit_acpt_abo_incomp
, min_don_age_years = min_don_age/12
, max_don_age_years = max_don_age/12
, min_don_hgt_cm = min_don_hgt
, max_don_hgt_cm = max_don_hgt
, min_don_wgt_kg =
	CASE
		WHEN doncrit_min_wgt_unit = 'K' THEN min_don_wgt
		WHEN doncrit_min_wgt_unit = 'L' THEN min_don_wgt / 2.205
		ELSE 0
	END
, max_don_wgt_kg = 
	CASE
		WHEN doncrit_max_wgt_unit = 'K' THEN max_don_wgt
		WHEN doncrit_max_wgt_unit = 'L' THEN max_don_wgt / 2.205
		ELSE 9999
	END
, max_don_miles
, min_don_age_import_years = doncrit_min_age_import/12
, max_don_age_import_years = doncrit_max_age_import/12
, min_don_hgt_import_cm = doncrit_min_hgt_import
, max_don_hgt_import_cm = doncrit_max_hgt_import
, min_don_wgt_import_kg = doncrit_min_wgt_import
, max_don_wgt_import_kg = doncrit_max_wgt_import
, don_gender_req = 
	CASE
		WHEN doncrit_gender_req = 'F' THEN 'F' -- DONOR HAS TO BE FEMALE
		WHEN doncrit_gender_req = 'M' THEN 'M' -- DONOR HAS TO BE MALE
		ELSE null -- EITHER
	END
, acpt_hbv_nat_pos = 
	CASE
		WHEN doncrit_acpt_hbv_nat_pos = 'Y' THEN 1
		ELSE 0
	END
, acpt_hcv_nat_pos = 
	CASE
		WHEN doncrit_acpt_hcv_nat_pos = 'Y' THEN 1
		ELSE 0
	END
, acpt_smoker = 
	CASE
		WHEN doncrit_acpt_hist_cig = 'Y' THEN 1
		ELSE 0
	END
, acpt_dcd = 
	CASE
		WHEN doncrit_acpt_dcd = 'Y' THEN 1
		ELSE 0
	END
, acpt_dcd_import = 
	CASE
		WHEN doncrit_acpt_dcd_import = 'Y' THEN 1
		ELSE 0
	END
, has_unacceptable_antigens =
	CASE
		WHEN antigen_ty = 'U' THEN 1-- antigen_ty = 'N' or antigen_ty = 'U' THEN 1
		ELSE 0
	END
, prelim_xmatch_req =
	CASE
		WHEN prelim_xmatch_yn = 'Y' THEN 1
		ELSE 0
	END
, verified_flg as cand_abo_verified
, acpt_hbcorepos =
	CASE
		WHEN doncrit_acpt_hbcorepos = 'Y' THEN 1
		ELSE 0
	END
into #wlreg
from 
	(select wa.wl_id
	, wa.wlreg_audit_id
	, row_number()over(partition by wa.wl_id order by wa.chg_dt desc, wa.wlreg_audit_id desc) as RowNumber
	, wa.px_id
	, wa.chg_ty
	, wa.wl_org
	, wa.listing_ctr_cd
	, wa.listing_ctr_ty
	, wa.listing_dt
	, wat.doncrit_acpt_abo_incomp
	, wat.doncrit_min_age as min_don_age
	, wat.doncrit_min_age_unit
	, wat.doncrit_max_age as max_don_age
	, wat.doncrit_max_age_unit
	, wat.doncrit_min_hgt as min_don_hgt
	, wat.doncrit_min_hgt_unit
	, wat.doncrit_max_hgt as max_don_hgt
	, wat.doncrit_max_hgt_unit
	, wat.doncrit_min_wgt as min_don_wgt
	, wat.doncrit_min_wgt_unit
	, wat.doncrit_max_wgt as max_don_wgt
	, wat.doncrit_max_wgt_unit
	, wat.doncrit_max_mile as max_don_miles
	, wat.doncrit_min_age_import
	, wat.doncrit_max_age_import
	, wat.doncrit_min_hgt_import
	, wat.doncrit_max_hgt_import
	, wat.doncrit_min_wgt_import
	, wat.doncrit_max_wgt_import
	, wat.doncrit_gender_req
	, wat.doncrit_acpt_hbv_nat_pos
	, wat.doncrit_acpt_hcv_nat_pos
	, wat.doncrit_acpt_hist_cig
	, wat.doncrit_acpt_dcd
	, wat.doncrit_acpt_dcd_import
	, waa.antigen_ty
	, wa.prelim_xmatch_req as prelim_xmatch_yn
	, wa.verified_flg
	--, wa.unos_cand_stat_cd
	, wat.doncrit_acpt_hbcorepos
	from dbo.wlreg_audit wa
	join dbo.wlreg_audit_thor wat on wa.wlreg_audit_id = wat.wlreg_audit_id
	left join 
		(select antigen_ty 
		, wlreg_audit_id
		from dbo.wlreg_audit_antigens) waa
	on wa.wlreg_audit_id = waa.wlreg_audit_id 
	where wa.chg_dt <= @wl_date)x
where RowNumber = 1
and wl_id not in (2427,100085,100113,100114,100115,100116,100117,100118,100119,100120,100186,100187,100188,100189,101830)
and chg_ty in ('A','B','J','M','T') --Add(A),BackDt(B),Adjust(J),Mod(M),Trans(T)
and wl_org = @wl_org

select px_id
, abo
, dob
into #px_demo
from
	(select px.px_id
	, row_number()over(partition by px.px_id order by px.chg_dt desc, px.px_demo_audit_id desc) as RowNumber
	, px.abo
	, px.dob
	, px.chg_ty
	from #wlreg w
	join dbo.px_demo_audit px on w.px_id = px.px_id
	where px.don_id is null
	and px.chg_dt <= @wl_date)x
where RowNumber = 1
and chg_ty in ('A','M') --Add(A),Mod(M)

select x.txc_ctr_cd
, x.txc_ctr_ty
, t.OPO_Ctr_Cd
, t.OPO_Ctr_Ty
, wl_org
, longitude
, latitude
into #waitlistcenter1809
from
	(select txc_ctr_cd
	, txc_ctr_ty
	, wl_org
	, row_number()over(partition by txc_ctr_cd, txc_ctr_ty, wl_org order by chg_dt desc) as RowNumber
	, longitude
	, latitude
	, chg_ty
	from dbo.waitlist_center_audit_1809
	where chg_dt <= @wl_date)x
left join 
	(select OPO_Ctr_Cd
	, OPO_Ctr_Ty
	, TXC_Ctr_Cd
	, TXC_Ctr_Ty
	, ROW_NUMBER()over(partition by TXC_Ctr_Cd, TXC_Ctr_Ty order by TXC_Ctr_Cd, TXC_Ctr_Ty) as opo_rownumber
	from Gamgee1903.dbo.SERVED_OPO_TXC_AUDIT)t
on t.TXC_Ctr_Cd = x.txc_ctr_cd and t.TXC_Ctr_Ty = x.txc_ctr_ty
where RowNumber = 1 and opo_rownumber = 1
and chg_ty in ('A','M') --Add(A),Mod(M)

select ID
, region
, ctr_cd
, ctr_ty
into #institution
from 
	(select ID
	, region
	, ctr_cd
	, ctr_ty
	from Gamgee1903.dbo.institution)x

select InstitutionId
, ProvidersId
into #Institution_Providers
from
	(select InstitutionId
	, ProvidersId
	, row_number()over(partition by Institution_Providers_Id order by ChangeDate desc, Id desc) as RowNumber
	, ChangeType
	from dbo.Institution_Providers_Audit
	where ChangeDate <= @wl_date)x
where RowNumber = 1
and ChangeType in ('A','M') --Add(A),Mod(M)

select ProvidersId
, Latitude
, Longitude
, active_flg
into #providers
from
	(select ProvidersId
	, row_number()over(partition by ProvidersId order by chg_dt desc, provider_audit_id desc) as RowNumber
	, Latitude
	, Longitude
	, chg_ty
	, active_flg
	from dbo.providers_audit
	where ProvidersId is not null
	and chg_dt <= @wl_date)x
where RowNumber = 1
and chg_ty in ('A','M') --Add(A),Mod(M)

select wl_id
, match_LAS
, end_dt
into #LAS_current
from
	(select w.wl_id
	, row_number()over(partition by w.wl_id order by wa.chg_dt desc, wa.wlreg_audit_id desc) as RowNumber
	, las.match_LAS
	, las.end_dt
	from #wlreg w
	join dbo.wlreg_audit wa on w.wl_id = wa.wl_id
	join dbo.LAS_Audit las on wa.wlreg_audit_id = las.wlreg_audit_id
	where las.end_dt <= @wl_date)x
where RowNumber = 1

select pediatric_lung_priority_id
, wl_id
, lung_priority
, priority_listing_dt
, active
, chg_ty
into #pediatric_lung_priority
from
	(select row_number()over(partition by pl.pediatric_lung_priority_id order by pl.chg_dt desc, pl.pediatric_lung_priority_audit_id desc) as RowNumber
	, pl.pediatric_lung_priority_id
	, w.wl_id
	, pl.[priority] as lung_priority
	, pl.priority_listing_dt
	, pl.active
	, pl.chg_ty
	from #wlreg w
	join dbo.pediatric_lung_priority_audit pl on w.wl_id = pl.wl_id
	where chg_dt <= @wl_date)x
where RowNumber = 1
and chg_ty in ('A','M') --Add(A),Mod(M)

select wlreg_titer_thor_id
, wl_id
, titer_typeA_id
, titer_typeB_id
, treatment_received_date
, titer_typeA_date
, titer_typeB_date
into #wlreg_titer_thor
from
	(select t.wlreg_titer_thor_id 
	, row_number()over(partition by t.wlreg_titer_thor_id order by t.chg_dt desc, t.wlreg_titer_thor_audit_id desc) as RowNumber 
	, w.wl_id
	, t.titer_typeA_id
	, t.titer_typeB_id
	, t.treatment_received_date
	, t.titer_typeA_date
	, t.titer_typeB_date
	, t.chg_ty
	from #wlreg w
	join dbo.wlreg_titer_thor_audit t on t.wl_id = w.wl_id
	where t.chg_dt <= @wl_date)x
where RowNumber = 1
and chg_ty in ('A','M') --Add(A),Mod(M)

/*aggregate and order tables*/

select wl_id
, unos_cand_stat_cd
, unos_cand_stat_dt
, row_number()over(partition by wl_id order by unos_cand_stat_dt asc) as RowNumber
, row_number()over(partition by wl_id order by unos_cand_stat_dt desc) as dt_RowNumber
into #inactive_stat
from 
	(select w.wl_id
	, wa.unos_cand_stat_cd
	, wa.unos_cand_stat_dt
	from #wlreg w 
	join dbo.wlreg_audit wa on w.wl_id = wa.wl_id
	where wa.chg_dt <= @wl_date
	and wa.chg_ty in ('A','M') --Add(A),Mod(M)
	group by w.wl_id
	, wa.unos_cand_stat_cd
	, wa.unos_cand_stat_dt)x

select wl_id
, sum(inactive_stat_days) as inactive_stat_days_all
into #inactive_stat_all
from
	(select is1.wl_id
	, is1.unos_cand_stat_cd
	, case when is2.unos_cand_stat_dt is not null then cast((is2.unos_cand_stat_dt-is1.unos_cand_stat_dt) as numeric(10,2))
		   when is2.unos_cand_stat_dt is null then cast((@wl_date-is1.unos_cand_stat_dt) as numeric(10,2)) end as inactive_stat_days
	from #inactive_stat is1
	left join #inactive_stat is2 on is1.wl_id = is2.wl_id and is1.RowNumber = is2.RowNumber-1
	where is1.unos_cand_stat_cd in (1999,2999,3999,4099,4999,5099,5999,6999,7999,8099,8999,9099,9999))x --Temporarily Inactive
group by wl_id

select w.wl_id
, max(ex.las_except_status_dt) as exception_dt
into #LAS_exception_approved
from #wlreg w
join dbo.las_except_audit ex on w.wl_id = ex.wl_id
where ex.las_except_status_id = 1 --approved
and ex.chg_dt <= @wl_date
and ex.chg_ty in ('A','M') --Add(A),Mod(M)
group by w.wl_id

select wl_id
, lung_priority
into #lung_priority_recent
from
	(select wl_id
	, row_number()over(partition by wl_id order by priority_listing_dt desc) as RowNumber
	, lung_priority
	from #pediatric_lung_priority
	where active = 1)x
where RowNumber = 1

select wl_id
, max(titer_type_date) as max_titer_type_date1
into #max_titer_type_date1
from 
	(select wl_id
	, titer_typeA_date as titer_type_date
	from #wlreg_titer_thor
	union
	select wl_id
	, titer_typeB_date
	from #wlreg_titer_thor)x
group by wl_id

select wl_id
, max(titer_type_date) as max_titer_type_date2
, max(treatment_received_date) as max_treatment_received_date
into #max_titer_type_date2
from 
	(select wl_id
	, titer_typeA_date as titer_type_date
	, treatment_received_date
	from #wlreg_titer_thor
	where titer_typeA_id in (6,7,8,9,10) --1:16(6),1:32(7),1:64(8),1:128(9),1:256(10)
	union
	select wl_id
	, titer_typeB_date as titer_type_date
	, null
	from #wlreg_titer_thor
	where titer_typeB_id in (6,7,8,9,10))x --1:16(6),1:32(7),1:64(8),1:128(9),1:256(10)
group by wl_id

select wl_id
, priority_listing_dt
into #priority_waiting_time
from
	(select pl.wl_id
	, row_number()over(partition by pl.wl_id order by pl.priority_listing_dt asc) as RowNumber
	, pl.priority_listing_dt
	from #pediatric_lung_priority pl
	join 
		(select wl_id
		, max(priority_listing_dt) as max_priority_listing_dt
		from #pediatric_lung_priority
		where lung_priority = 2
		group by wl_id) pl2 on pl.wl_id = pl2.wl_id
	where pl.priority_listing_dt > pl2.max_priority_listing_dt)x
where RowNumber = 1
union
select wl_id
, min(priority_listing_dt)
from #pediatric_lung_priority pl
where wl_id not in 
	(select wl_id
	from #pediatric_lung_priority pl
	where lung_priority = 2
	group by wl_id)
group by wl_id

/*join tables and view results*/

--select * from(
select w.wlreg_audit_id as cand_id
, cast((@wl_date-px.dob) as numeric(10,2))/365.25 as cand_age_years
, cand_bloodtype = 
	CASE
		WHEN px.abo = 'AB' or px.abo = 'A1B' or px.abo = 'A2B' THEN 'AB'
		WHEN px.abo = 'A' or px.abo = 'A1' or px.abo = 'A2' THEN 'A'
		WHEN px.abo = 'B' THEN 'B'
		WHEN px.abo = 'O' THEN 'O'
	END
--, px.abo as cand_bloodtype
, case when @wl_date <= '2018-09-25' then wc.latitude --based on zip code (see 1810 OPTN database changes)
	   when @wl_date > '2018-09-25' then p.Latitude end as Latitude --based on address (see 1810 OPTN database changes)
, case when @wl_date <= '2018-09-25' then wc.longitude --based on zip code (see 1810 OPTN database changes)
	   when @wl_date > '2018-09-25' then p.Longitude end as Longitude --based on address (see 1810 OPTN database changes)
, l.match_LAS as cand_LAS
, coalesce(cast((@wl_date-w.listing_dt) as numeric(10,2))-isa.inactive_stat_days_all,cast((@wl_date-w.listing_dt) as numeric(10,2))) as cand_active_waiting_time
, l.end_dt as cand_LAS_update_time
, le.exception_dt as cand_LAS_exception_time
, lp.lung_priority as cand_priority
, --cand_group = 
	case when lp.lung_priority = 1 then 'priority1'
		 when lp.lung_priority = 2 then 'priority2'
		 else 'LAS'
	end as cand_group
, case when w.doncrit_acpt_abo_incomp = 'Y' 
       and cast((@wl_date-px.dob) as numeric(10,2))/365.25 < 1 
	   and lp.lung_priority = 1
	   and cast((@wl_date-m1.max_titer_type_date1) as numeric(10,2)) <= 30 then 1
	   when w.doncrit_acpt_abo_incomp = 'Y' 
	   and cast((@wl_date-px.dob) as numeric(10,2))/365.25 >= 1 
	   and lp.lung_priority = 1
	   and cast((w.listing_dt-px.dob) as numeric(10,2))/365.25 < 2
	   and cast((@wl_date-m2.max_titer_type_date2) as numeric(10,2)) <= 30 
	   and (max_treatment_received_date is null or cast((m2.max_titer_type_date2-m2.max_treatment_received_date) as numeric(10,2)) > 30) then 1
	   else 0 end as cand_incomp_abo_eligible
, cast((@wl_date-pw.priority_listing_dt) as numeric(10,2)) as cand_ped_priority_waiting_time_days
, case when lp.lung_priority is not null then cast((@wl_date-w.listing_dt) as numeric(10,2))
       else null end as cand_ped_total_waiting_time_days
, max_don_age_years
, min_don_age_years
, max_don_hgt_cm
, min_don_hgt_cm
, max_don_wgt_kg
, min_don_wgt_kg
, max_don_miles
, min_don_age_import_years
, max_don_age_import_years
, min_don_hgt_import_cm
, max_don_hgt_import_cm
, max_don_wgt_import_kg
, min_don_wgt_import_kg
, p.active_flg as is_program_active
, wc.OPO_Ctr_Cd
, wc.OPO_Ctr_Ty
, i.region as cand_region
, don_gender_req
, acpt_hbv_nat_pos
, acpt_hcv_nat_pos
, acpt_smoker
, acpt_dcd
, acpt_dcd_import
, has_unacceptable_antigens
, cand_is_active = 
	CASE
		WHEN unos_cand_stat_cd in (1999,2999,3999,4099,4999,5099,5999,6999,7999,8099,8999,9099,9999) THEN 0
		ELSE 1
	END
, prelim_xmatch_req
, cand_abo_verified
, acpt_hbcorepos
from #wlreg w
join #px_demo px on w.px_id = px.px_id
left join #waitlistcenter1809 wc on w.listing_ctr_cd = wc.txc_ctr_cd and w.listing_ctr_ty = wc.txc_ctr_ty and w.wl_org = wc.wl_org
--left join dbo.institution i on w.listing_ctr_cd = i.ctr_cd and w.listing_ctr_ty = i.ctr_ty
left join #institution i on w.listing_ctr_cd = i.ctr_cd and w.listing_ctr_ty = i.ctr_ty
left join #Institution_Providers ip on i.ID = ip.InstitutionId 
left join #providers p on ip.ProvidersId = p.ProvidersId
left join #LAS_current l on w.wl_id = l.wl_id
left join #inactive_stat ins on w.wl_id = ins.wl_id and ins.dt_RowNumber = 1
left join #inactive_stat_all isa on w.wl_id = isa.wl_id
left join #LAS_exception_approved le on w.wl_id = le.wl_id
left join #lung_priority_recent lp on w.wl_id = lp.wl_id
left join #max_titer_type_date1 m1 on w.wl_id = m1.wl_id
left join #max_titer_type_date2 m2 on w.wl_id = m2.wl_id
left join #priority_waiting_time pw on w.wl_id = pw.wl_id

GO


