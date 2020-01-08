USE [Gamgee1903]
GO
/****** Object:  StoredProcedure [dbo].[LiverWaitlistSnapshot]    Script Date: 8/22/2019 1:40:32 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[LiverWaitlistSnapshot] @wl_date datetime --@wl_org varchar(2), @wl_date datetime
as

DECLARE @wl_org varchar(4) = '%LI%'

/*drop temp tables*/
if object_id('tempdb.dbo.#wlreg') is not null drop table #wlreg
if object_id('tempdb.dbo.#px_demo') is not null drop table #px_demo
if object_id('tempdb.dbo.#waitlistcenter1809') is not null drop table #waitlistcenter1809
if object_id('tempdb.dbo.#institution') is not null drop table #institution
if object_id('tempdb.dbo.#Institution_Providers') is not null drop table #Institution_Providers
if object_id('tempdb.dbo.#providers') is not null drop table #providers
if object_id('tempdbo.dbo.#stat_history_temp1') is not null drop table #stat_history_temp1
if object_id('tempdbo.dbo.#stat_history_temp2') is not null drop table #stat_history_temp2
if object_id('tempdbo.dbo.#stat_history') is not null drop table #stat_history
if object_id('tempdb.dbo.#current_stat') is not null drop table #current_stat
if object_id('tempdb.dbo.#times_at_stats') is not null drop table #times_at_stats
if object_id('tempdb.dbo.#time_at_1a') is not null drop table #time_at_1a
if object_id('tempdb.dbo.#all_time_at_1a') is not null drop table #all_time_at_1a
if object_id('tempdb.dbo.#time_at_1b') is not null drop table #time_at_1b
if object_id('tempdb.dbo.#all_time_at_1b') is not null drop table #all_time_at_1b
if object_id('tempdb.dbo.#time_at_current_or_higher') is not null drop table #time_at_current_or_higher
if object_id('tempdb.dbo.#all_time_at_current_or_higher') is not null drop table #all_time_at_current_or_higher

/*create temp tables from audit tables*/
select wl_id
, wlreg_audit_id
, px_id
, wl_org
, listing_ctr_cd
, listing_ctr_ty
, listing_dt
, unos_cand_stat_cd
, unos_cand_stat_dt
, MELD_PELD_Lab_Score =
	case when MELD_PELD_Lab_Score > 40 then 40
	else MELD_PELD_Lab_Score end
, MELD_or_PELD
, doncrit_acpt_abo_incomp
, min_don_age_years = min_don_age/12
, max_don_age_years = max_don_age/12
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
, max_don_age_import_years = doncrit_max_age_import/12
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
, prelim_xmatch_req =
	CASE
		WHEN prelim_xmatch_yn = 'Y' THEN 1
		ELSE 0
	END
, verified_flg as cand_abo_verified
, doncrit_max_peak_sodium as max_peak_sodium
, doncrit_max_peak_SGOT as max_peak_sgot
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
	, wa.unos_cand_stat_cd
	, wa.unos_cand_stat_dt
	, wal.MELD_PELD_Lab_Score
	, wal.MELD_or_PELD
	, wal.doncrit_acpt_abo_incomp
	, wal.doncrit_min_age as min_don_age
	, wal.doncrit_min_age_unit
	, wal.doncrit_max_age as max_don_age
	, wal.doncrit_max_age_unit
	, wal.doncrit_min_wgt as min_don_wgt
	, wal.doncrit_min_wgt_unit
	, wal.doncrit_max_wgt as max_don_wgt
	, wal.doncrit_max_wgt_unit
	, wal.doncrit_max_mile as max_don_miles
	, wal.doncrit_min_age_import
	, wal.doncrit_max_age_import
	, wal.doncrit_acpt_hbv_nat_pos
	, wal.doncrit_acpt_hcv_nat_pos
	, wal.doncrit_acpt_dcd
	, wal.doncrit_acpt_dcd_import
	, wal.doncrit_max_peak_sodium
	, wal.doncrit_max_peak_SGOT
	, wa.prelim_xmatch_req as prelim_xmatch_yn
	, wa.verified_flg
	from dbo.wlreg_audit wa
	join dbo.wlreg_audit_liin wal on wa.wlreg_audit_id = wal.wlreg_audit_id
	where wa.chg_dt <= @wl_date)x
where RowNumber = 1
and wl_id not in (2427,100085,100113,100114,100115,100116,100117,100118,100119,100120,100186,100187,100188,100189,101830)
and chg_ty in ('A','B','J','M','T') --Add(A),BackDt(B),Adjust(J),Mod(M),Trans(T)
and wl_org like @wl_org
and wlreg_audit_id in
	(select wlreg_audit_id
	from Gamgee1903.dbo.ptr_li
	where match_id = '1111923'
	and ptr_sequence_num is not null)


select px_id
, abo
, dob
, convert(int, cast((@wl_date-dob) as numeric(10,2))/365.25) as cand_age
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
	from Gamgee1903.dbo.waitlist_center_audit_1809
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
	--and OPO_Ctr_Ty = 'OP1'
	and OPO_Ctr_Cd != 'CARO'*/
	)t
on t.TXC_Ctr_Cd = x.txc_ctr_cd and t.TXC_Ctr_Ty = x.txc_ctr_ty
where RowNumber = 1 --and wl_org like 'LI' --and opo_rownumber = 1 
and x.chg_ty in ('A','M') --Add(A),Mod(M)
--order by txc_ctr_cd, txc_ctr_ty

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
, active_flg
, Latitude
, Longitude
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


select was.wlreg_audit_id
--, row_number()over(partition by was.wlreg_audit_id order by was.acum_time desc) as RowNumber
, RowNumber = 2
, was.acum_time
, was.adjust_time
, was.cand_stat_cd
, lcs.descrip
, lcs.MELD_PELD_Score
, age_group
into #stat_history_temp1
from Gamgee1903.dbo.wlreg_audit_stat was
join #wlreg w on w.wlreg_audit_id = was.wlreg_audit_id
left join 
	(select * from Gamgee1903.dbo.lkup_cand_stat
	where wl_org like @wl_org) lcs
on was.cand_stat_cd = lcs.id
left join
	(select wlreg_audit_id
	, age_group 
	from Gamgee1903.dbo.stat_just_audit
	where wl_org like @wl_org) sja
on was.wlreg_audit_id = sja.wlreg_audit_id

select w.wlreg_audit_id
--, row_number()over(partition by was.wlreg_audit_id order by was.acum_time desc) as RowNumber
, RowNumber = 1
, acum_time = DATEDIFF(second, w.unos_cand_stat_dt, @wl_date)
, adjust_time = 0
, w.unos_cand_stat_cd as cand_stat_cd
, lcs.descrip
, lcs.MELD_PELD_Score	
, age_group
into #stat_history_temp2
from #wlreg w
join #px_demo px on px.px_id = w.px_id
left join 
	(select * from Gamgee1903.dbo.lkup_cand_stat_Audit
	where wl_org like @wl_org) lcs
on w.unos_cand_stat_cd = lcs.id
left join
	(select wlreg_audit_id
	, age_group 
	from Gamgee1903.dbo.stat_just_audit
	where wl_org like @wl_org) sja
on w.wlreg_audit_id = sja.wlreg_audit_id

select * 
into #stat_history
from #stat_history_temp1
union (select * from #stat_history_temp2)


select wlreg_audit_id
, cand_stat_cd as current_stat
, MELD_PELD_Score
into #current_stat
from 
	(select wlreg_audit_id
	, cand_stat_cd
	, MELD_PELD_Score
	, RowNumber
	from #stat_history)x
where RowNumber = 1


select wlreg_audit_id
, cand_stat_cd
, time_at_stat = acum_time + adjust_time
into #times_at_stats
from #stat_history

/*
select sh1.wlreg_audit_id
, sh1.cand_stat_cd
, time_at_stat = 
	case
		when sh2.cand_stat_cd is null then sh1.acum_time
		else sh1.acum_time - sh2.acum_time
	end
into #times_at_stats
from #stat_history sh1
left join #stat_history sh2 
on sh1.wlreg_audit_id = sh2.wlreg_audit_id and sh1.RowNumber = sh2.RowNumber-1
*/

select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_1a
into #time_at_1a
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd = 6011
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_1a = 
	CASE 
		WHEN ta1.time_at_1a is null THEN 0
		ELSE ta1.time_at_1a--/3600 --seconds to hours
	END
into #all_time_at_1a
from #wlreg w
left join #time_at_1a ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_1b
into #time_at_1b
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd = 6012
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_1b = 
	CASE 
		WHEN ta1.time_at_1b is null THEN 0
		ELSE ta1.time_at_1b--/3600 --seconds to hours
	END
into #all_time_at_1b
from #wlreg w
left join #time_at_1b ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id


select sh.wlreg_audit_id
, sum(convert(bigint,time_at_stat)) as time_at_current_or_higher
into #time_at_current_or_higher
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
left join #current_stat cs
on cs.wlreg_audit_id = sh.wlreg_audit_id
where (sh.cand_stat_cd > 6100
and sh.cand_stat_cd < 6300
and sh.cand_stat_cd >= current_stat) or sh.cand_stat_cd in (6011, 6012)
group by sh.wlreg_audit_id


select w.wlreg_audit_id
, time_at_current_or_higher =
	CASE
		WHEN tach.time_at_current_or_higher is null THEN 0
		ELSE tach.time_at_current_or_higher--/3600 --seconds to hours
	END
into #all_time_at_current_or_higher
from #wlreg w
left join #time_at_current_or_higher tach
on w.wlreg_audit_id = tach.wlreg_audit_id


select * from(
select w.wlreg_audit_id as cand_id
, cand_age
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
, i.region as cand_region
, cand_stat = 
	CASE 
		WHEN current_stat = 6011 and cand_age < 18 THEN 'ped_1A'
		WHEN current_stat = 6011 and cand_age >= 18 THEN 'adult_1A'
		WHEN current_stat = 6012 and cand_age < 18 THEN 'ped_1B'
		ELSE MELD_or_PELD
	END
--, w.MELD_PELD_Lab_Score as cand_meld_peld
, cs.MELD_PELD_Score as cand_meld_peld
, my_time_at_1a =
	case when time_at_1a is null then 0
	else time_at_1a end
, my_time_at_1b =
	case when time_at_1b is null then 0
	else time_at_1b end
, my_time_at_current_or_higher =
	case when time_at_current_or_higher is null then 0
	else time_at_current_or_higher end
, total_time = time_at_1a + time_at_1b + time_at_current_or_higher
, max_don_age_years
, min_don_age_years
, max_don_wgt_kg
, min_don_wgt_kg
, max_don_miles
, min_don_age_import_years
, max_don_age_import_years
, is_program_active = 
	CASE 
		WHEN p.active_flg = 0 or center_active = 0 THEN 0
		ELSE 1
	END
, acpt_hbv_nat_pos
, acpt_hcv_nat_pos
, acpt_dcd
, acpt_dcd_import
, cand_is_active = 
	CASE
		WHEN current_stat = 6999 THEN 0
		ELSE 1
	END
, prelim_xmatch_req
, cand_abo_verified
, w.max_peak_sodium
, w.max_peak_sgot
from #wlreg w
join #px_demo px on w.px_id = px.px_id
left join #waitlistcenter1809 wc on w.listing_ctr_cd = wc.txc_ctr_cd and w.listing_ctr_ty = wc.txc_ctr_ty and w.wl_org = wc.wl_org
left join #institution i on w.listing_ctr_cd = i.ctr_cd and w.listing_ctr_ty = i.ctr_ty
left join #Institution_Providers ip on i.ID = ip.InstitutionId 
left join #providers p on ip.ProvidersId = p.ProvidersId
--left join #stat_history sh on sh.wlreg_audit_id = w.wlreg_audit_id and sh.RowNumber = 1
left join #current_stat cs on cs.wlreg_audit_id = w.wlreg_audit_id
--left join #times_at_stats tas on tas.wlreg_audit_id = w.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd
left join #all_time_at_1a ta1a on ta1a.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_1b ta1b on ta1b.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_current_or_higher tach on tach.wlreg_audit_id = w.wlreg_audit_id
--where current_stat != 6999 -- inactive
--and RowNumber = 1)x
--where not (cand_meld_peld is null and (cand_stat = 'MELD' or cand_stat = 'PELD'))
)x
where cand_stat is not null
order by cand_id

