USE [Gamgee1903]
GO
/****** Object:  StoredProcedure [dbo].[WaitlistSnapshot]    Script Date: 7/31/2019 11:21:22 AM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[IntestineWaitlistSnapshot] @wl_date datetime
as

DECLARE @wl_org varchar(4) = '%IN%'

-- 3010 is code for status 1
-- 3020 is code for status 2
-- 3999 is code for inactive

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
if object_id('tempdb.dbo.#time_at_1') is not null drop table #time_at_1
if object_id('tempdb.dbo.#all_time_at_1') is not null drop table #all_time_at_1
if object_id('tempdb.dbo.#time_at_2') is not null drop table #time_at_2
if object_id('tempdb.dbo.#all_time_at_2') is not null drop table #all_time_at_2
if object_id('tempdb.dbo.#time_at_inactive') is not null drop table #time_at_inactive
if object_id('tempdb.dbo.#all_time_at_inactive') is not null drop table #all_time_at_inactive

/*create temp tables from audit tables*/
select wl_id
, wlreg_audit_id
, px_id
, wl_org
, listing_ctr_cd
, listing_ctr_ty
, tiebreaker_dt
, unos_cand_stat_cd
, unos_cand_stat_dt
, doncrit_min_age_import/12 as min_don_age_years
, doncrit_max_age_import/12 as max_don_age_years
, doncrit_min_wgt as min_don_wgt_kg
, doncrit_max_wgt as max_don_wgt_kg
, doncrit_max_mile as max_don_miles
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
	, wal.doncrit_min_age_import
	, wal.doncrit_max_age_import
	, wal.doncrit_min_wgt
	, wal.doncrit_max_wgt
	, wal.doncrit_max_mile
	from dbo.wlreg_audit wa
	join dbo.wlreg_audit_liin wal on wa.wlreg_audit_id = wal.wlreg_audit_id
	where wa.chg_dt <= @wl_date)x
where RowNumber = 1
and wl_id not in (2427,100085,100113,100114,100115,100116,100117,100118,100119,100120,100186,100187,100188,100189,101830)
and chg_ty in ('A','B','J','M','T') --Add(A),BackDt(B),Adjust(J),Mod(M),Trans(T)
and wl_org like @wl_org
/*and wlreg_audit_id in
	(select wlreg_audit_id
	from Gamgee1903.dbo.ptr_in
	where match_id = '1111590'
	and wlreg_audit_id is not null
	group by wlreg_audit_id)*/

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

select was.wlreg_audit_id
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

select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_1
into #time_at_1
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd = 3010
group by sh.wlreg_audit_id

select w.wlreg_audit_id
, time_at_1 = 
	CASE 
		WHEN ta1.time_at_1 is null THEN 0
		ELSE ta1.time_at_1
	END
into #all_time_at_1
from #wlreg w
left join #time_at_1 ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id

select sh.wlreg_audit_id
, sum(time_at_stat) as time_at_2
into #time_at_2
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd = 3020
group by sh.wlreg_audit_id

select w.wlreg_audit_id
, time_at_2 = 
	CASE 
		WHEN ta1.time_at_2 is null THEN 0
		ELSE ta1.time_at_2--/3600 --seconds to hours
	END
into #all_time_at_2
from #wlreg w
left join #time_at_2 ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id

select sh.wlreg_audit_id
, time_at_inactive = 
	case when sum(time_at_stat)/86400 <= 30 then sum(time_at_stat)
	else 30 * 86400 end -- an inactive candidate can accrue waiting time for up to 30 days
into #time_at_inactive
from #stat_history sh
left join #times_at_stats tas
on sh.wlreg_audit_id = tas.wlreg_audit_id and tas.cand_stat_cd = sh.cand_stat_cd and sh.acum_time + sh.adjust_time = tas.time_at_stat
where sh.cand_stat_cd = 3999
group by sh.wlreg_audit_id

select w.wlreg_audit_id
, time_at_inactive = 
	CASE 
		WHEN ta1.time_at_inactive is null THEN 0
		ELSE ta1.time_at_inactive--/3600 --seconds to hours
	END
into #all_time_at_inactive
from #wlreg w
left join #time_at_inactive ta1
on w.wlreg_audit_id = ta1.wlreg_audit_id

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

select w.wlreg_audit_id as cand_id
, px.cand_age
, cand_bloodtype = 
	CASE
		WHEN px.abo = 'AB' or px.abo = 'A1B' or px.abo = 'A2B' THEN 'AB'
		WHEN px.abo = 'A' or px.abo = 'A1' or px.abo = 'A2' THEN 'A'
		WHEN px.abo = 'B' THEN 'B'
		WHEN px.abo = 'O' THEN 'O'
	END
, wc.OPO_Ctr_Cd as cand_opo_ctr_cd
, wc.OPO_Ctr_Ty as cand_opo_ctr_ty
, i.region as cand_region
, waiting_time = time_at_1 + time_at_2 + time_at_inactive
, cand_stat =
	case when current_stat = 3010 then '1'
	when current_stat = 3020 then '2'
	else 'inactive' end
, case when @wl_date <= '2018-09-25' then wc.latitude --based on zip code (see 1810 OPTN database changes)
	   when @wl_date > '2018-09-25' then p.Latitude end as cand_latitude --based on address (see 1810 OPTN database changes)
, case when @wl_date <= '2018-09-25' then wc.longitude --based on zip code (see 1810 OPTN database changes)
	   when @wl_date > '2018-09-25' then p.Longitude end as cand_longitude --based on address (see 1810 OPTN database changes)
, min_don_age_years
, max_don_age_years
, min_don_wgt_kg
, max_don_wgt_kg
, max_don_miles
from #wlreg w
join #px_demo px on w.px_id = px.px_id
left join #waitlistcenter1809 wc on w.listing_ctr_cd = wc.txc_ctr_cd and w.listing_ctr_ty = wc.txc_ctr_ty and w.wl_org = wc.wl_org
left join #institution i on w.listing_ctr_cd = i.ctr_cd and w.listing_ctr_ty = i.ctr_ty
left join #Institution_Providers ip on i.ID = ip.InstitutionId 
left join #providers p on ip.ProvidersId = p.ProvidersId
left join #current_stat cs on cs.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_1 ta1 on ta1.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_2 ta2 on ta2.wlreg_audit_id = w.wlreg_audit_id
left join #all_time_at_inactive tai on tai.wlreg_audit_id = w.wlreg_audit_id


