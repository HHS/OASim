USE [Gamgee1903]
GO
/****** Object:  StoredProcedure [dbo].[HeartDonorSnapshot]    Script Date: 10/23/2019 12:31:08 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO


ALTER procedure [dbo].[HLDonorSnapshot] @match_id varchar(7)--@org varchar(4), @match_id varchar(7)
as

--DECLARE @wl_org as varchar = '%HR%'

/*drop temp tables*/
if object_id('tempdb.dbo.#donor') is not null drop table #donor
if object_id('tempdb.dbo.#don_cad') is not null drop table #don_cad
if object_id('tempdb.dbo.#don_disposition') is not null drop table #don_disposition
if object_id('tempdb.dbo.#don_hosp') is not null drop table #don_hosp
if object_id('tempdb.dbo.#don_providers') is not null drop table #don_providers
if object_id('tempdb.dbo.#matchorg') is not null drop table #matchorg
if object_id('tempdb.dbo.#don_hist') is not null drop table #don_hist

select don_id
, abo
, age_in_months
, gender
, wgt_kg
, hgt_cm
, opo_ctr_cd
, opo_ctr_ty
, don_hosp_provider_num
, don_hosp_provider_ty
, anti_hcv_hemo_dil_cd as is_anti_hcv
, verified_flg
, hbcore_stat
into #donor
from Gamgee1903.dbo.donor
where age_in_months is not null
and abo is not null

select don_id 
, donor_cad_id
into #don_cad
from Gamgee1903.dbo.donor_cad
/*
select don_id
, disposition
, don_org 
into #don_disposition
from
	(select 
	don_id
	, disposition
	, don_org 
	, ROW_NUMBER()over(partition by don_id order by chg_dt desc) as RowNumber
	from Gamgee1903.dbo.donor_disposition_audit
	--where disposition = 5 and 
	where don_org like @wl_org
	and don_id in
		(select don_id from Gamgee1903.dbo.matchorg
		where match_id = @match_id
		group by don_id))x
where RowNumber = 1
*/
select hcv_nat
, hbv_nat
, don_id
, hist_cig
, non_hr_beat
, time_for_xmatch as xmatch_time
, match_opo_ctr_cd
, match_opo_ctr_ty
, don_hosp_provider_num
, don_hosp_provider_ty
, hist_cad
into #matchorg
from Gamgee1903.dbo.matchorg
where match_id = @match_id

select ProvidersId
, opo_ctr_cd
, opo_ctr_ty
, provider_num
, provider_mbr_ty
into #don_hosp
from Gamgee1903.dbo.donorhospital
where opo_ctr_cd is not null or opo_ctr_ty is not null or provider_num is not null or provider_mbr_ty is not null

select Id
, provider_num
, provider_mbr_ty 
, Latitude
, Longitude
into #don_providers
from Gamgee1903.dbo.providers 
where Latitude is not null

select region
, ctr_cd
, ctr_ty
into #don_institution
from 
	(select region
	, ctr_cd
	, ctr_ty
	from Gamgee1903.dbo.institution)x

select d.don_id
, d.age_in_months/12 as don_age
, d.wgt_kg as don_wgt_kg
, d.gender as don_gender
, d.hgt_cm as don_hgt_cm
, p.Latitude as don_latitude
, p.Longitude as don_longitude
, don_bloodtype = 
	CASE
		WHEN d.abo = 'AB' or d.abo = 'A1B' or d.abo = 'A2B' THEN 'AB'
		WHEN d.abo = 'A' or d.abo = 'A1' or d.abo = 'A2' THEN 'A'
		WHEN d.abo = 'B' THEN 'B'
		WHEN d.abo = 'O' THEN 'O'
	END
--, dh.opo_ctr_cd as don_opo_ctr_cd
--,- dh.opo_ctr_ty as don_opo_ctr_ty
, m.match_opo_ctr_cd as don_opo_ctr_cd
, m.match_opo_ctr_ty as don_opo_ctr_ty
, i.region as don_region
, hbv_nat =
	CASE
		WHEN m.hbv_nat = 'P' or m.hbv_nat = 'PD' THEN 1
		ELSE 0
	END
, hcv_nat =
	CASE
		WHEN m.hcv_nat = 'P' or m.hcv_nat = 'PD' THEN 1
		ELSE 0
	END
, is_smoker =
	CASE
		WHEN m.hist_cig = 'Y' THEN 1
		ELSE 0 -- null or 'N' becomes just 0
	END
, is_dcd = 
	CASE
		WHEN m.non_hr_beat = '1' THEN 1
		ELSE 0
	END
, anti_hcv = 
	CASE
		WHEN d.is_anti_hcv = 'Y' THEN 1
		ELSE 0
	END
, time_for_xmatch = 
	CASE
		WHEN xmatch_time = 'Y' THEN 1
		ELSE 0
	END
, verified_flg as don_abo_verified
, don_hbcore_pos = 
	CASE
		WHEN hbcore_stat = 1 THEN 1
		ELSE 0
	END
, don_hist_cad =
	case when hist_cad = 'Y' then 1
	else 0 end
from #donor d
join #don_cad dc on d.don_id = dc.don_id
--join #don_disposition dd on d.don_id = dd.don_id and dc.don_id = dd.don_id
--join Gamgee1903.dbo.lkup_don_org lkup_o on dd.don_org = lkup_o.cd
--left join Gamgee1903.dbo.lkup_feedback_disposition lkup_d on dd.disposition = lkup_d.cd
join #matchorg m on d.don_id = m.don_id
left join #don_hosp dh on d.opo_ctr_cd = dh.opo_ctr_cd and d.opo_ctr_ty = dh.opo_ctr_ty and d.don_hosp_provider_num = dh.provider_num and d.don_hosp_provider_ty = dh.provider_mbr_ty
join #don_providers p on dh.ProvidersId = p.Id and dh.provider_num = p.provider_num and dh.provider_mbr_ty = p.provider_mbr_ty
left join #don_institution i on d.opo_ctr_cd = i.ctr_cd and d.opo_ctr_ty = i.ctr_ty
--m.don_hosp_provider_num = p.provider_num and m.don_hosp_provider_ty = p.provider_mbr_ty
