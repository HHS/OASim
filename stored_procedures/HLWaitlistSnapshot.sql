USE [Gamgee1903]
GO
/****** Object:  StoredProcedure [dbo].[HeartWaitlistSnapshot]    Script Date: 10/23/2019 8:38:09 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[HLWaitlistSnapshot] @wl_date datetime
as

-- 1010 and 2010 are codes for status 1A
-- 1020 and 2020 are codes for status 1B
-- 1030 and 2030 are codes for status 2
-- 1999 and 2999 are codes for inactive

/*drop temp tables*/
if object_id('tempdb.dbo.#wlreg') is not null drop table #wlreg
if object_id('tempdb.dbo.#px_demo') is not null drop table #px_demo
if object_id('tempdb.dbo.#waitlistcenter1809') is not null drop table #waitlistcenter1809
if object_id('tempdb.dbo.#institution') is not null drop table #institution
if object_id('tempdb.dbo.#Institution_Providers') is not null drop table #Institution_Providers
if object_id('tempdb.dbo.#providers') is not null drop table #providers
if object_id('tempdb.dbo.#inactive_stat') is not null drop table #inactive_stat
if object_id('tempdb.dbo.#inactive_stat_all') is not null drop table #inactive_stat_all
if object_id('tempdb.dbo.#max_titer_type_date1') is not null drop table #max_titer_type_date1
if object_id('tempdb.dbo.#max_titer_type_date2') is not null drop table #max_titer_type_date2
if object_id('tempdb.dbo.#wlreg_titer_thor') is not null drop table #wlreg_titer_thor
if object_id('tempdb.dbo.#stat_history_temp1') is not null drop table #stat_history_temp1
if object_id('tempdb.dbo.#stat_history_temp2') is not null drop table #stat_history_temp2
if object_id('tempdb.dbo.#stat_history') is not null drop table #stat_history
if object_id('tempdb.dbo.#current_stat') is not null drop table #current_stat
if object_id('tempdb.dbo.#times_at_stats') is not null drop table #times_at_stats
if object_id('tempdb.dbo.#time_at_adult_1a') is not null drop table #time_at_adult_1a
if object_id('tempdb.dbo.#all_time_at_adult_1a') is not null drop table #all_time_at_adult_1a
if object_id('tempdb.dbo.#time_at_ped_1a') is not null drop table #time_at_ped_1a
if object_id('tempdb.dbo.#all_time_at_ped_1a') is not null drop table #all_time_at_ped_1a
if object_id('tempdb.dbo.#time_at_adult_1b') is not null drop table #time_at_adult_1b
if object_id('tempdb.dbo.#all_time_at_adult_1b') is not null drop table #all_time_at_adult_1b
if object_id('tempdb.dbo.#time_at_ped_1b') is not null drop table #time_at_ped_1b
if object_id('tempdb.dbo.#all_time_at_ped_1b') is not null drop table #all_time_at_ped_1b
if object_id('tempdb.dbo.#time_at_adult_2') is not null drop table #time_at_adult_2
if object_id('tempdb.dbo.#all_time_at_adult_2') is not null drop table #all_time_at_adult_2
if object_id('tempdb.dbo.#time_at_ped_2') is not null drop table #time_at_ped_2
if object_id('tempdb.dbo.#all_time_at_ped_2') is not null drop table #all_time_at_ped_2

/*create temp tables from audit tables*/
select wl_id
, wlreg_audit_id
, px_id
, wl_org
, listing_ctr_cd
, listing_ctr_ty
, listing_dt
, tiebreaker_dt
, unos_cand_stat_cd
, unos_cand_stat_dt
, doncrit_acpt_abo_incomp
, eligible_aboA
, eligible_aboAB
, eligible_aboB
, min_don_age_years = min_don_age/12
, max_don_age_years = max_don_age/12
, min_don_hgt_cm = min_don_hgt
, max_don_hgt_cm = max_don_hgt
, min_don_wgt_kg = min_don_wgt
	--CASE
		--WHEN doncrit_min_wgt_unit = 'K' THEN min_don_wgt
		--WHEN doncrit_min_wgt_unit = 'L' THEN min_don_wgt / 2.205
		--ELSE 0
	--END
, max_don_wgt_kg = max_don_wgt
	--CASE
		--WHEN doncrit_max_wgt_unit = 'K' THEN max_don_wgt
		--WHEN doncrit_max_wgt_unit = 'L' THEN max_don_wgt / 2.205
		--ELSE 9999
	--END
, max_don_miles
, min_don_age_import_years = doncrit_min_age_import/12
, doncrit_min_age_unit
, max_don_age_import_years = doncrit_max_age_import/12
, doncrit_max_age_unit
, min_don_hgt_import_cm = doncrit_min_hgt_import
, doncrit_min_hgt_unit
, max_don_hgt_import_cm = doncrit_max_hgt_import
, doncrit_max_hgt_unit
, min_don_wgt_import_kg = doncrit_min_wgt_import
, doncrit_min_wgt_unit
, max_don_wgt_import_kg = doncrit_max_wgt_import
, doncrit_max_wgt_unit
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
/*, has_unacceptable_antigens =
	CASE
		WHEN antigen_ty = 'U' THEN 1-- antigen_ty = 'N' or antigen_ty = 'U' THEN 1
		ELSE 0
	END*/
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
, acpt_hist_cad = 
	case
		when doncrit_acpt_hist_cad = 'Y' then 1
		else 0
	end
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
	, wa.tiebreaker_dt
	, wa.unos_cand_stat_cd
	, wa.unos_cand_stat_dt
	, wat.doncrit_acpt_abo_incomp
	, wat.eligible_aboA
	, wat.eligible_aboAB
	, wat.eligible_aboB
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
	, wa.prelim_xmatch_req as prelim_xmatch_yn
	, wa.verified_flg
	, wat.doncrit_acpt_hbcorepos
	, wat.doncrit_acpt_hist_cad
	from dbo.wlreg_audit wa
	join dbo.wlreg_audit_thor wat on wa.wlreg_audit_id = wat.wlreg_audit_id
	where wa.chg_dt <= @wl_date)x
where RowNumber = 1
and wl_id not in (2427,100085,100113,100114,100115,100116,100117,100118,100119,100120,100186,100187,100188,100189,101830)
and chg_ty in ('A','B','J','M','T') --Add(A),BackDt(B),Adjust(J),Mod(M),Trans(T)
and wl_org in ('HL','HR')
/*and wlreg_audit_id in
	(select wlreg_audit_id
	from Gamgee1903.dbo.ptr_hr_hl
	where match_id = '1111617'
	and wlreg_audit_id is not null
	group by wlreg_audit_id)*/

--select * from #wlreg

select px_id
, abo
, dob
, convert(int,cast((@wl_date-dob) as numeric(10,2))/365.25) as cand_age
, convert(int,cast((tiebreaker_dt-dob) as numeric(10,2))/365.25) as age_at_listing
into #px_demo
from
	(select px.px_id
	, row_number()over(partition by px.px_id order by px.chg_dt desc, px.px_demo_audit_id desc) as RowNumber
	, px.abo
	, px.dob
	, px.chg_ty
	, tiebreaker_dt
	from #wlreg w
	join dbo.px_demo_audit px on w.px_id = px.px_id
	where px.don_id is null
	and px.chg_dt <= @wl_date)x
where RowNumber = 1
and chg_ty in ('A','M') --Add(A),Mod(M)

--select * from #wlreg w
--join #px_demo px on w.px_id = px.px_id

select x.txc_ctr_cd
, x.txc_ctr_ty
, t.OPO_Ctr_Cd
, t.OPO_Ctr_Ty
, wl_org
, longitude
, latitude
, temp_program_stat
, center_active =
	CASE
		WHEN temp_program_stat = 7000 THEN 0
		ELSE 1
	END
into #waitlistcenter1809
from
	(select txc_ctr_cd
	, txc_ctr_ty
	, wl_org
	, row_number()over(partition by txc_ctr_cd, txc_ctr_ty, wl_org order by chg_dt desc) as RowNumber
	, longitude
	, latitude
	, chg_ty
	, temp_program_stat
	from dbo.waitlist_center_audit_1809
	where chg_dt <= @wl_date)x
left join 
	(
	select * from (
	select *, ROW_NUMBER()over(partition by TXC_Ctr_Cd, TXC_Ctr_Ty order by chg_dt desc) as RowNumber2 from (
	select *, ROW_NUMBER()over(partition by TXC_Ctr_Cd, TXC_Ctr_Ty, OPO_Ctr_Cd, OPO_Ctr_Ty order by chg_dt desc) as RowNumber1
	from Gamgee1903.dbo.SERVED_OPO_TXC_AUDIT ) x
	where RowNumber1 = 1 and chg_ty != 'D' ) y
	where RowNumber2 = 1
	/*select OPO_Ctr_Cd
	, OPO_Ctr_Ty
	, TXC_Ctr_Cd
	, TXC_Ctr_Ty
	, ROW_NUMBER()over(partition by TXC_Ctr_Cd, TXC_Ctr_Ty order by TXC_Ctr_Cd, TXC_Ctr_Ty) as opo_rownumber
	from Gamgee1903.dbo.SERVED_OPO_TXC_AUDIT
	where chg_dt <= @wl_date
	--and OPO_Ctr_Ty = 'OP1'*/
	)t
on t.TXC_Ctr_Cd = x.txc_ctr_cd and t.TXC_Ctr_Ty = x.txc_ctr_ty
where RowNumber = 1 --and opo_rownumber = 1
and x.chg_ty in ('A','M') --Add(A),Mod(M)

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
/*lect * from #wlreg w
join #px_demo px on w.px_id = px.px_id
left join #waitlistcenter1809 wc on w.listing_ctr_cd = wc.txc_ctr_cd and w.listing_ctr_ty = wc.txc_ctr_ty and w.wl_org = wc.wl_org
left join #institution i on w.listing_ctr_cd = i.ctr_cd and w.listing_ctr_ty = i.ctr_ty
left join #Institution_Providers ip on i.ID = ip.InstitutionId 
left join #providers p on ip.ProvidersId = p.ProvidersId
left join #max_titer_type_date1 m1 on w.wl_id = m1.wl_id
left join #max_titer_type_date2 m2 on w.wl_id = m2.wl_id
*/
select was.wlreg_audit_id
, cand_age
--, row_number()over(partition by was.wlreg_audit_id order by was.acum_time desc) as RowNumber
, RowNumber = 2
, was.acum_time
, was.adjust_time
, was.cand_stat_cd
, lcs.descrip
, age_group
into #stat_history_temp1
from Gamgee1903.dbo.wlreg_audit_stat was
join #wlreg w on w.wlreg_audit_id = was.wlreg_audit_id
join #px_demo px on px.px_id = w.px_id
left join 
	(select * from Gamgee1903.dbo.lkup_cand_stat_Audit
	where wl_org in ('HL','HR')) lcs
on was.cand_stat_cd = lcs.id
left join
	(select wlreg_audit_id
	, age_group 
	from Gamgee1903.dbo.stat_just_audit
	where wl_org in ('HL','HR')) sja
on was.wlreg_audit_id = sja.wlreg_audit_id

select w.wlreg_audit_id
, cand_age
--, row_number()over(partition by was.wlreg_audit_id order by was.acum_time desc) as RowNumber
, RowNumber = 1
, acum_time = DATEDIFF(second, w.unos_cand_stat_dt, @wl_date)
, adjust_time = 0
, w.unos_cand_stat_cd as cand_stat_cd
, lcs.descrip
, age_group
into #stat_history_temp2
from #wlreg w
join #px_demo px on px.px_id = w.px_id
left join 
	(select * from Gamgee1903.dbo.lkup_cand_stat_Audit
	where wl_org in ('HL','HL')) lcs
on w.unos_cand_stat_cd = lcs.id
left join
	(select wlreg_audit_id
	, age_group 
	from Gamgee1903.dbo.stat_just_audit
	where wl_org in ('HL','HR')) sja
on w.wlreg_audit_id = sja.wlreg_audit_id

select *
into #stat_history
from #stat_history_temp1
union (select * from #stat_history_temp2)

/*
select * from #wlreg w
join #stat_history sh on w.wlreg_audit_id = sh.wlreg_audit_id
where w.wlreg_audit_id in
	(select w.wlreg_audit_id from #wlreg w
	left join Gamgee1903.dbo.stat_just_audit sja 
	on w.wlreg_audit_id = sja.wlreg_audit_id)
order by w.wlreg_audit_id

select * from #wlreg w
left join Gamgee1903.dbo.stat_just_audit sja on w.wlreg_audit_id = sja.wlreg_audit_id
where w.wlreg_audit_id in
	(select w.wlreg_audit_id from #wlreg w
	join #stat_history sh
	on w.wlreg_audit_id = sh.wlreg_audit_id)
order by w.wlreg_audit_id
*/

select wlreg_audit_id
, cand_stat_cd as current_stat
, cand_stat = 
	CASE
		WHEN cand_stat_cd in (1010, 2010) and (age_group = 'A' or (age_group is null and cand_age >= 18)) THEN 'adult_1A'
		WHEN cand_stat_cd in (1010, 2010) and (age_group = 'P' or cand_age < 18) THEN 'ped_1A'
		WHEN cand_stat_cd in (1020, 2020) and (age_group = 'A' or (age_group is null and cand_age >= 18)) THEN 'adult_1B'
		WHEN cand_stat_cd in (1020, 2020) and (age_group = 'P' or cand_age < 18) THEN 'ped_1B'
		WHEN cand_stat_cd in (1030, 2030) and (age_group = 'A' or (age_group is null and cand_age >= 18)) THEN 'adult_2'
		WHEN cand_stat_cd in (1030, 2030) and (age_group = 'P' or cand_age < 18) THEN 'ped_2'
	END
, descrip
into #current_stat
from 
	(select wlreg_audit_id
	, cand_stat_cd
	, age_group
	, cand_age
	, RowNumber
	, descrip
	from #stat_history)x
where RowNumber = 1

select wlreg_audit_id --sh1.wlreg_audit_id
, cand_stat_cd --sh1.cand_stat_cd
, time_at_stat = acum_time + adjust_time
	--case
		--when sh2.cand_stat_cd is null then sh1.acum_time + sh1.adjust_time
		--else sh1.acum_time - sh2.acum_time + sh1.adjust_time
	--end
into #times_at_stats
from #stat_history --sh1
--left join #stat_history sh2 
--on sh1.wlreg_audit_id = sh2.wlreg_audit_id and sh1.RowNumber = sh2.RowNumber-1
/*
select * from #stat_history where wlreg_audit_id = 37325113

select w.wlreg_audit_id, sh.*, tas.* from #wlreg w
left join #stat_history sh on w.wlreg_audit_id = sh.wlreg_audit_id
left join #times_at_stats tas on tas.wlreg_audit_id = sh.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where w.wlreg_audit_id = 37325113
*/

select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_adult_1a
into #time_at_adult_1a
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd in (1010, 2010)
and (sh.age_group = 'A' or (sh.age_group is null and cand_age >= 18))
group by sh.wlreg_audit_id




select w.wlreg_audit_id
, time_at_adult_1a = 
	CASE 
		WHEN ta1.time_at_adult_1a is null THEN 0
		ELSE ta1.time_at_adult_1a--/3600 --seconds to hours
	END
into #all_time_at_adult_1a
from #wlreg w
left join #time_at_adult_1a ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_ped_1a
into #time_at_ped_1a
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd in (1010, 2010)
and (sh.age_group = 'P' or cand_age < 18)
group by sh.wlreg_audit_id
/*
select * from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
left join #time_at_ped_1a ta1 on sh.wlreg_audit_id = ta1.wlreg_audit_id
where sh.wlreg_audit_id = 37325113
*/

select w.wlreg_audit_id
, time_at_ped_1a = 
	CASE 
		WHEN ta1.time_at_ped_1a is null THEN 0
		ELSE ta1.time_at_ped_1a--/3600 --seconds to hours
	END
into #all_time_at_ped_1a
from #wlreg w
left join #time_at_ped_1a ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_adult_1b
into #time_at_adult_1b
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd in (1020, 2020, 1010, 2010)
and (sh.age_group = 'A' or (sh.age_group is null and cand_age >= 18))
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_adult_1b = 
	CASE 
		WHEN ta1.time_at_adult_1b is null THEN 0
		ELSE ta1.time_at_adult_1b--/3600 --seconds to hours
	END
into #all_time_at_adult_1b
from #wlreg w
left join #time_at_adult_1b ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_ped_1b
into #time_at_ped_1b
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd in (1020, 2020, 1010, 2010)
and (sh.age_group = 'P' or cand_age < 18)
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_ped_1b = 
	CASE 
		WHEN ta1.time_at_ped_1b is null THEN 0
		ELSE ta1.time_at_ped_1b--/3600 --seconds to hours
	END
into #all_time_at_ped_1b
from #wlreg w
left join #time_at_ped_1b ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_adult_2
into #time_at_adult_2
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd in (1030, 2030, 1020, 2020, 1010, 2010)
and (sh.age_group = 'A' or (sh.age_group is null and cand_age >= 18))
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_adult_2 = 
	CASE 
		WHEN ta1.time_at_adult_2 is null THEN 0
		ELSE ta1.time_at_adult_2--/3600 --seconds to hours
	END
into #all_time_at_adult_2
from #wlreg w
left join #time_at_adult_2 ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_ped_2
into #time_at_ped_2
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd in (1030, 2030, 1020, 2020, 1010, 2010)
and (sh.age_group = 'P' or cand_age < 18)
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_ped_2 = 
	CASE 
		WHEN ta1.time_at_ped_2 is null THEN 0
		ELSE ta1.time_at_ped_2--/3600 --seconds to hours
	END
into #all_time_at_ped_2
from #wlreg w
left join #time_at_ped_2 ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


/*join tables and view results*/

select w.wlreg_audit_id as cand_id
--, w.unos_cand_stat_dt
--, x.distance
--, w.wl_id
--, w.listing_dt
, current_stat
--, descrip
, px.cand_age
, px.age_at_listing
, cand_bloodtype = 
	CASE
		WHEN px.abo = 'AB' or px.abo = 'A1B' or px.abo = 'A2B' THEN 'AB'
		WHEN px.abo = 'A' or px.abo = 'A1' or px.abo = 'A2' THEN 'A'
		WHEN px.abo = 'B' THEN 'B'
		WHEN px.abo = 'O' THEN 'O'
	END
, wc.OPO_Ctr_Cd as cand_opo_ctr_cd
, wc.OPO_Ctr_Ty as cand_opo_ctr_ty
, case when @wl_date <= '2018-09-25' then wc.latitude --based on zip code (see 1810 OPTN database changes)
	   when @wl_date > '2018-09-25' then p.Latitude end as cand_latitude --based on address (see 1810 OPTN database changes)
, case when @wl_date <= '2018-09-25' then wc.longitude --based on zip code (see 1810 OPTN database changes)
	   when @wl_date > '2018-09-25' then p.Longitude end as cand_longitude --based on address (see 1810 OPTN database changes)
, cand_stat
, time_at_adult_1a
, time_at_ped_1a
, time_at_adult_1b
, time_at_ped_1b
, time_at_adult_2
, time_at_ped_2
, total_time = time_at_adult_1a + time_at_ped_1a + time_at_adult_1b + time_at_ped_1b + time_at_adult_2 + time_at_ped_2
, cand_incompat_elig_A =
	case
		when w.doncrit_acpt_abo_incomp = 'Y' and eligible_aboA = 1 then 1
		else 0
	end
, cand_incompat_elig_AB =
	case
		when w.doncrit_acpt_abo_incomp = 'Y' and eligible_aboAB = 1 then 1
		else 0
	end
, cand_incompat_elig_B =
	case
		when w.doncrit_acpt_abo_incomp = 'Y' and eligible_aboB = 1 then 1
		else 0
	end
, max_don_age_years
--, doncrit_max_age_unit
, min_don_age_years
--, doncrit_min_age_unit
, max_don_hgt_cm
--, doncrit_max_hgt_unit
, min_don_hgt_cm
--, doncrit_min_hgt_unit
, max_don_wgt_kg
--, doncrit_max_wgt_unit
, min_don_wgt_kg
--, doncrit_min_wgt_unit
, max_don_miles
, min_don_age_import_years
, max_don_age_import_years
, min_don_hgt_import_cm
, max_don_hgt_import_cm
, max_don_wgt_import_kg
, min_don_wgt_import_kg
, is_program_active = 
	CASE 
		WHEN p.active_flg = 0 or center_active = 0 THEN 0
		ELSE 1
	END
, don_gender_req
, acpt_hbv_nat_pos
, acpt_hcv_nat_pos
, acpt_smoker
, acpt_dcd
, acpt_dcd_import
, cand_is_active = 
	CASE
		WHEN current_stat = 2999 or current_stat = 1999 or current_stat is null THEN 0
		ELSE 1
	END
, prelim_xmatch_req
, cand_abo_verified
, acpt_hbcorepos
, acpt_hist_cad
from #wlreg w
join #px_demo px on w.px_id = px.px_id
left join #waitlistcenter1809 wc on w.listing_ctr_cd = wc.txc_ctr_cd and w.listing_ctr_ty = wc.txc_ctr_ty and w.wl_org = wc.wl_org
left join #institution i on w.listing_ctr_cd = i.ctr_cd and w.listing_ctr_ty = i.ctr_ty
left join #Institution_Providers ip on i.ID = ip.InstitutionId 
left join #providers p on ip.ProvidersId = p.ProvidersId
--left join #inactive_stat ins on w.wl_id = ins.wl_id and ins.dt_RowNumber = 1
--left join #inactive_stat_all isa on w.wl_id = isa.wl_id
left join #max_titer_type_date1 m1 on w.wl_id = m1.wl_id
left join #max_titer_type_date2 m2 on w.wl_id = m2.wl_id
left join #current_stat cs on cs.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_adult_1a ta1a on ta1a.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_ped_1a tp1a on tp1a.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_adult_1b ta1b on ta1b.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_ped_1b tp1b on tp1b.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_adult_2 ta2 on ta2.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_ped_2 tp2 on tp2.wlreg_audit_id = w.wlreg_audit_id
left join (select * from Gamgee1903.dbo.ptr_hr_hl where match_id = 1115116) x on w.wlreg_audit_id = x.wlreg_audit_id
--where current_stat in (2010, 2020, 2030)--, 2999)
order by cand_id


